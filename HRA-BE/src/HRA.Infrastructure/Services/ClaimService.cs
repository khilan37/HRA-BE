using HRA.Application.DTOs.Claims;
using HRA.Application.Interfaces;
using HRA.Domain.Entities;
using HRA.Domain.Enums;
using HRA.Domain.Interfaces;

namespace HRA.Infrastructure.Services;

public class ClaimService : IClaimService
{
    private readonly IRepository<Claim> _claimRepo;
    private readonly IRepository<Employee> _employeeRepo;
    private readonly IRepository<Employer> _employerRepo;
    private readonly IRepository<OcrResult> _ocrResultRepo;
    private readonly IHraLedgerService _ledgerService;
    private readonly HRA.Application.Common.Interfaces.IEmailService _emailService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAutoApprovalEngine _autoApprovalEngine;
    private readonly INotificationService _notificationService;
    private readonly IEmployeeEnrollmentService _employeeEnrollmentService;

    public ClaimService(
        IRepository<Claim> claimRepo,
        IRepository<Employee> employeeRepo,
        IRepository<Employer> employerRepo,
        IRepository<OcrResult> ocrResultRepo,
        IHraLedgerService ledgerService,
        HRA.Application.Common.Interfaces.IEmailService emailService,
        IUnitOfWork unitOfWork,
        IAutoApprovalEngine autoApprovalEngine,
        INotificationService notificationService,
        IEmployeeEnrollmentService employeeEnrollmentService)
    {
        _claimRepo = claimRepo;
        _employeeRepo = employeeRepo;
        _employerRepo = employerRepo;
        _ocrResultRepo = ocrResultRepo;
        _ledgerService = ledgerService;
        _emailService = emailService;
        _unitOfWork = unitOfWork;
        _autoApprovalEngine = autoApprovalEngine;
        _notificationService = notificationService;
        _employeeEnrollmentService = employeeEnrollmentService;
    }

    public async Task<ClaimResponse> SubmitClaimAsync(Guid employeeId, SubmitClaimRequest request)
    {
        var employee = await EnsureEmployeeExistsAsync(employeeId);
        await EnsureCoverageEligibilityAsync(employeeId);

        if (request.ServiceDate > DateTime.UtcNow)
            throw new InvalidOperationException("Service date cannot be mathematically engineered into the future.");

        // Validate claim amount doesn't exceed HRA balance
        var currentBalance = await _ledgerService.GetBalanceAsync(employeeId);
        if (request.ClaimedAmount > currentBalance)
            throw new InvalidOperationException($"Claimed amount ${request.ClaimedAmount} exceeds HRA balance ${currentBalance}.");

        // Generate unique claim number
        var claimCount = await _claimRepo.CountAsync();
        var claimNumber = $"CLM-{DateTime.UtcNow.Year}-{(claimCount + 1):D5}";

        var claim = new Claim
        {
            ClaimNumber = claimNumber,
            ServiceDate = DateTime.SpecifyKind(request.ServiceDate, DateTimeKind.Utc),
            ProviderName = request.ProviderName,
            ProviderNPI = request.ProviderNPI ?? string.Empty,
            Description = request.Description,
            ExpenseCategory = request.ExpenseCategory,
            ClaimedAmount = request.ClaimedAmount,
            Status = ClaimStatus.Submitted,
            SubmittedAt = DateTime.UtcNow,
            EmployeeId = employeeId,
            EmployerId = employee.EmployerId,
            ActivityLogs = new List<ClaimActivityLog>
            {
                new() 
                {
                    Action = "Submitted",
                    PerformedBy = employeeId.ToString(),
                    Notes = "Initial claim submitted by employee."
                }
            }
        };

        await _claimRepo.AddAsync(claim);

        bool isAutoApproved = false;

        if (request.OcrResultId.HasValue)
        {
            var ocrResult = await _ocrResultRepo.GetByIdAsync(request.OcrResultId.Value);
            if (ocrResult != null)
            {
                ocrResult.ClaimId = claim.Id;
                claim.IsOcrProcessed = true;
                claim.OcrConfidenceScore = (decimal)ocrResult.OverallConfidence;
                await _ocrResultRepo.UpdateAsync(ocrResult);

                isAutoApproved = await _autoApprovalEngine.RunApprovalRulesAsync(claim, ocrResult, employee);
                await _claimRepo.UpdateAsync(claim);
            }
        }

        // Fire and Forget SMTP transmission (non-blocking) + In-app notifications
        if (isAutoApproved)
        {
            _ = _emailService.SendEmailAsync(
                employee.Email,
                $"Claim Approved - AI Validation",
                $"<h3>Hello {employee.FirstName},</h3><p>Your {claim.ExpenseCategory} claim for {claim.ClaimedAmount:C} has been automatically approved by our AI Validation System!</p><p>Your receipt exactly matched your HRA Plan coverage rules. No manual review is needed.</p>"
            );
            _ = _notificationService.CreateAsync(employee.UserId, "Claim Auto-Approved", $"Your {claim.ExpenseCategory} claim for {claim.ClaimedAmount:C} was approved by AI.", "ClaimApproved", "/employee/claims");
        }
        else if (claim.Status == ClaimStatus.FlaggedForReview)
        {
            _ = _emailService.SendEmailAsync(
                employee.Email,
                $"Claim Under Review: {claim.ClaimNumber}",
                $"<h3>Hello {employee.FirstName},</h3><p>We received your claim for {claim.ClaimedAmount:C}. Our AI engine placed it under manual review due to a receipt inconsistency (${claim.ReviewNotes}). We will notify you once your employer approves it.</p>"
            );
            _ = _notificationService.CreateAsync(employee.UserId, "Claim Under Review", $"Your claim {claim.ClaimNumber} for {claim.ClaimedAmount:C} is under manual review.", "ClaimFlagged", "/employee/claims");
        }
        else
        {
            _ = _emailService.SendEmailAsync(
                employee.Email,
                $"Claim Submitted: {claim.ClaimNumber}",
                $"<h3>Hello {employee.FirstName},</h3><p>We have successfully received your {claim.ExpenseCategory} claim for {claim.ClaimedAmount:C}. It is currently pending employer review.</p>"
            );
            _ = _notificationService.CreateAsync(employee.UserId, "Claim Submitted", $"Your {claim.ExpenseCategory} claim for {claim.ClaimedAmount:C} was submitted successfully.", "ClaimSubmitted", "/employee/claims");
        }

        return MapToResponse(claim);
    }

    public async Task<ClaimResponse> GetClaimAsync(Guid claimId)
    {
        var claim = await _claimRepo.GetByIdAsync(claimId)
            ?? throw new InvalidOperationException("Claim not found.");
        return MapToResponse(claim);
    }

    public async Task<ClaimListResponse> GetEmployeeClaimsAsync(Guid employeeId, int page = 1, int pageSize = 20)
    {
        var claims = await _claimRepo.FindAsync(c => c.EmployeeId == employeeId);
        var total = claims.Count;
        var paged = claims.OrderByDescending(c => c.CreatedAt)
                          .Skip((page - 1) * pageSize)
                          .Take(pageSize)
                          .Select(MapToResponse)
                          .ToList();

        return new ClaimListResponse { Claims = paged, TotalCount = total, Page = page, PageSize = pageSize };
    }

    public async Task<ClaimListResponse> GetEmployerClaimsAsync(Guid employerId, int page = 1, int pageSize = 20, string? status = null)
    {
        var employees = await _employeeRepo.FindAsync(e => e.EmployerId == employerId);
        var employeeIds = employees.Select(e => e.Id).ToHashSet();

        var allClaims = await _claimRepo.FindAsync(c => employeeIds.Contains(c.EmployeeId));

        if (!string.IsNullOrEmpty(status) && Enum.TryParse<ClaimStatus>(status, true, out var statusEnum))
            allClaims = allClaims.Where(c => c.Status == statusEnum).ToList();

        var total = allClaims.Count;
        var paged = allClaims.OrderByDescending(c => c.CreatedAt)
                             .Skip((page - 1) * pageSize)
                             .Take(pageSize)
                             .Select(MapToResponse)
                             .ToList();

        return new ClaimListResponse { Claims = paged, TotalCount = total, Page = page, PageSize = pageSize };
    }

    public async Task<ClaimResponse> ReviewClaimAsync(Guid claimId, ReviewClaimRequest request, string reviewerId)
    {
        var claim = await _claimRepo.GetByIdAsync(claimId)
            ?? throw new InvalidOperationException("Claim not found.");

        if (claim.Status != ClaimStatus.Submitted && claim.Status != ClaimStatus.UnderReview && claim.Status != ClaimStatus.FlaggedForReview)
            throw new InvalidOperationException($"Claim in status '{claim.Status}' cannot be reviewed.");

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            claim.Status = request.Decision;
            claim.ReviewedAt = DateTime.UtcNow;
            claim.ReviewedBy = reviewerId;
            claim.ReviewNotes = request.ReviewNotes;

            if (request.Decision == ClaimStatus.Approved)
            {
                claim.ApprovedAmount = request.ApprovedAmount ?? claim.ClaimedAmount;
                claim.Status = ClaimStatus.PaymentPending;

                // Debit the HRA ledger
                await _ledgerService.RecordClaimDebitAsync(claim.EmployeeId, claim.Id, claim.ApprovedAmount);
            }
            else if (request.Decision == ClaimStatus.Denied)
            {
                claim.DenialReason = request.DenialReason;
            }

            await _claimRepo.UpdateAsync(claim);
            await _unitOfWork.CommitTransactionAsync();

            var employee = await _employeeRepo.GetByIdAsync(claim.EmployeeId);
            if (employee != null)
            {
                var decisionHtml = request.Decision == ClaimStatus.Approved 
                    ? $"<h3 style='color:green;'>Claim Approved!</h3><p>Good news {employee.FirstName}! Your {claim.ExpenseCategory} claim {claim.ClaimNumber} for {claim.ApprovedAmount:C} has been fully approved by your administrator.</p>" 
                    : $"<h3 style='color:red;'>Claim Denied</h3><p>Unfortunately, your claim {claim.ClaimNumber} was denied. Reason: {claim.DenialReason}</p>";
                
                _ = _emailService.SendEmailAsync(
                    employee.Email,
                    $"Claim Update: {claim.ClaimNumber} - {request.Decision}",
                    decisionHtml
                );

                // In-app notification for claim review decision
                if (request.Decision == ClaimStatus.Approved)
                    _ = _notificationService.CreateAsync(employee.UserId, "Claim Approved", $"Your claim {claim.ClaimNumber} for {claim.ApprovedAmount:C} has been approved.", "ClaimApproved", "/employee/claims");
                else
                    _ = _notificationService.CreateAsync(employee.UserId, "Claim Denied", $"Your claim {claim.ClaimNumber} was denied. Reason: {claim.DenialReason}", "ClaimDenied", "/employee/claims");
            }

            return MapToResponse(claim);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }
    }

    public async Task<EmployeeDashboardResponse> GetEmployeeDashboardAsync(Guid employeeId)
    {
        var employee = await EnsureEmployeeExistsAsync(employeeId);

        var claims = await _claimRepo.FindAsync(c => c.EmployeeId == employeeId);
        var balance = await _ledgerService.GetBalanceAsync(employeeId);

        return new EmployeeDashboardResponse
        {
            HraBalance = balance,
            TotalClaimed = claims.Sum(c => c.ClaimedAmount),
            TotalApproved = claims.Where(c => c.Status == ClaimStatus.Approved || c.Status == ClaimStatus.PaymentPending || c.Status == ClaimStatus.PaymentCompleted).Sum(c => c.ApprovedAmount),
            TotalPaid = claims.Where(c => c.Status == ClaimStatus.PaymentCompleted).Sum(c => c.PaidAmount),
            PendingClaimsCount = claims.Count(c => c.Status == ClaimStatus.Submitted || c.Status == ClaimStatus.UnderReview),
            ApprovedClaimsCount = claims.Count(c => c.Status == ClaimStatus.Approved || c.Status == ClaimStatus.PaymentPending || c.Status == ClaimStatus.PaymentCompleted),
            DeniedClaimsCount = claims.Count(c => c.Status == ClaimStatus.Denied),
            RecentClaims = claims.OrderByDescending(c => c.CreatedAt).Take(5).Select(MapToResponse).ToList(),
            PlanName = employee.HraPlan?.PlanName ?? "None",
            PlanType = employee.HraPlan?.PlanType.ToString() ?? "N/A"
        };
    }

    public async Task UploadReceiptAsync(Guid claimId, string fileName, string blobUrl)
    {
        var claim = await _claimRepo.GetByIdAsync(claimId)
            ?? throw new InvalidOperationException("Claim not found.");

        claim.ReceiptFileName = fileName;
        claim.ReceiptBlobUrl = blobUrl;

        // Map abstract physical document to relational table
        claim.Documents.Add(new ClaimDocument
        {
            DocumentUrl = blobUrl,
            DocumentType = "Receipt",
            UploadedBy = claim.EmployeeId.ToString()
        });

        // Trigger immutable Audit Log
        claim.ActivityLogs.Add(new ClaimActivityLog
        {
            Action = "Receipt Uploaded",
            PerformedBy = claim.EmployeeId.ToString(),
            Notes = $"Secure PDF/Image {fileName} attached."
        });

        await _claimRepo.UpdateAsync(claim);
    }

    private static ClaimResponse MapToResponse(Claim claim)
    {
        return new ClaimResponse
        {
            Id = claim.Id,
            ClaimNumber = claim.ClaimNumber,
            ServiceDate = claim.ServiceDate,
            ProviderName = claim.ProviderName,
            Description = claim.Description,
            ExpenseCategory = claim.ExpenseCategory.ToString(),
            ClaimedAmount = claim.ClaimedAmount,
            ApprovedAmount = claim.ApprovedAmount,
            PaidAmount = claim.PaidAmount,
            Status = claim.Status.ToString(),
            DenialReason = claim.DenialReason,
            ReviewNotes = claim.ReviewNotes,
            SubmittedAt = claim.SubmittedAt,
            ReviewedAt = claim.ReviewedAt,
            PaidAt = claim.PaidAt,
            ReceiptFileName = claim.ReceiptFileName,
            IsOcrProcessed = claim.IsOcrProcessed,
            OcrConfidenceScore = claim.OcrConfidenceScore,
            IsFraudFlagged = claim.IsFraudFlagged,
            FraudScore = claim.FraudScore
        };
    }

    private async Task<Employee> EnsureEmployeeExistsAsync(Guid employeeId)
    {
        var employee = await _employeeRepo.GetByIdAsync(employeeId);
        if (employee == null)
        {
            var employer = (await _employerRepo.GetAllAsync()).FirstOrDefault();
            if (employer == null) 
            {
                employer = new Employer 
                {
                    Id = Guid.NewGuid(),
                    CompanyName = "Sandbox Org",
                    EIN = "00-0000000"
                };
                await _employerRepo.AddAsync(employer);
            }

            employee = new Employee
            {
                Id = employeeId,
                FirstName = "Sandbox",
                LastName = "User",
                Email = "sandbox@hra.local",
                Phone = "555-0199",
                HireDate = DateTime.UtcNow.AddYears(-1),
                HraBalance = 5000,
                IsActive = true,
                EmployerId = employer.Id
            };
            await _employeeRepo.AddAsync(employee);
        }

        if (employee.HraPlanId == null)
        {
            employee.HraPlan = new HraPlan
            {
                PlanName = "Premium ICHRA 2026",
                PlanType = HraPlanType.ICHRA,
                MonthlyContributionSingle = 1200,
                AnnualCapSingle = 14400,
                PlanStartDate = new DateTime(DateTime.UtcNow.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                PlanEndDate = new DateTime(DateTime.UtcNow.Year, 12, 31, 23, 59, 59, DateTimeKind.Utc),
                EligibleExpenseCategories = "[\"Medical\", \"Dental\", \"Vision\", \"Preventive\", \"DoctorVisit\", \"Prescription\", \"Hospital\", \"OtherQualified\"]",
                IsActive = true,
                EmployerId = employee.EmployerId
            };
            await _employeeRepo.UpdateAsync(employee);
        }

        return employee;
    }

    private async Task EnsureCoverageEligibilityAsync(Guid employeeId)
    {
        var hasActiveCoverage = await _employeeEnrollmentService.HasActiveCoverageAsync(employeeId);
        if (!hasActiveCoverage)
        {
            throw new InvalidOperationException("ACA coverage must be confirmed before submitting reimbursements under your ICHRA plan.");
        }
    }
}
