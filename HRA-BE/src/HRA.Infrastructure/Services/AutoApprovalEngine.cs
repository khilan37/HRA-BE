using System;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using HRA.Application.Interfaces;
using HRA.Domain.Entities;
using HRA.Domain.Enums;
using HRA.Domain.Interfaces;

namespace HRA.Infrastructure.Services;

public class AutoApprovalEngine : IAutoApprovalEngine
{
    private readonly IHraLedgerService _ledgerService;
    private readonly IRepository<HraPlan> _planRepo;
    private readonly IEmployeeEnrollmentService _employeeEnrollmentService;
    private readonly ILogger<AutoApprovalEngine> _logger;

    public AutoApprovalEngine(
        IHraLedgerService ledgerService,
        IRepository<HraPlan> planRepo,
        IEmployeeEnrollmentService employeeEnrollmentService,
        ILogger<AutoApprovalEngine> logger)
    {
        _ledgerService = ledgerService;
        _planRepo = planRepo;
        _employeeEnrollmentService = employeeEnrollmentService;
        _logger = logger;
    }

    public async Task<bool> RunApprovalRulesAsync(Claim claim, OcrResult ocrResult, Employee employee)
    {
        _logger.LogInformation("Starting Auto-Approval Engine evaluation for Claim {ClaimNumber}", claim.ClaimNumber);

        // Standard Fraud / Bad Capture Fallback
        if (ocrResult.OverallConfidence < 0.85f)
        {
            _logger.LogWarning("Claim {ClaimNumber} flagged due to low OCR confidence ({Confidence}).", claim.ClaimNumber, ocrResult.OverallConfidence);
            FlagClaim(claim, $"OCR Engine confidence too low ({(ocrResult.OverallConfidence * 100):F1}%). Manual verification required.");
            return false;
        }

        // Rule 1: Amounts must exactly match
        if (ocrResult.ExtractedAmount != claim.ClaimedAmount)
        {
            _logger.LogWarning("Claim {ClaimNumber} flagged. Amount mismatch. System extracted ${ExtractedAmount}, user claimed ${ClaimedAmount}.", 
                claim.ClaimNumber, ocrResult.ExtractedAmount, claim.ClaimedAmount);
            FlagClaim(claim, $"Receipt amount mismatch. Receipt specifies {ocrResult.ExtractedAmount:C} but user claimed {claim.ClaimedAmount:C}.");
            return false;
        }

        // Rule 2: HRA Rules Execution
        if (!employee.HraPlanId.HasValue)
        {
            _logger.LogWarning("Employee {EmployeeId} has no active plan assigned. Cannot auto-approve.", employee.Id);
            FlagClaim(claim, "Employee does not possess an active ACA-compliant HRA Plan.");
            return false;
        }

        var plan = await _planRepo.GetByIdAsync(employee.HraPlanId.Value);
        if (plan == null || !plan.IsActive)
        {
            FlagClaim(claim, "Employee HRA Plan is expired or inactive.");
            return false;
        }

        if (plan.PlanType == HraPlanType.ICHRA)
        {
            var hasActiveCoverage = await _employeeEnrollmentService.HasActiveCoverageAsync(employee.Id);
            if (!hasActiveCoverage)
            {
                FlagClaim(claim, "Employee ACA coverage attestation is missing or inactive.");
                return false;
            }
        }

        // Rule 3: Category Eligibility Match
        if (!IsCategoryEligible(claim.ExpenseCategory, plan.EligibleExpenseCategories))
        {
            FlagClaim(claim, $"Expense category '{claim.ExpenseCategory}' is not covered under the employee's active {plan.PlanName} limits.");
            return false;
        }

        // If all checks passed seamlessly:
        claim.Status = ClaimStatus.Approved;
        claim.ApprovedAmount = claim.ClaimedAmount;
        claim.ReviewNotes = "AUTO-APPROVED BY AI DECISION MATRIX";
        claim.ReviewedBy = "SYSTEM_OCR_ENGINE";
        claim.ReviewedAt = DateTime.UtcNow;

        _logger.LogInformation("Claim {ClaimNumber} SURPASSED all checks. Auto-approved for {Amount:C}", claim.ClaimNumber, claim.ApprovedAmount);

        // Instantly decrement ledger balances securely
        await _ledgerService.RecordClaimDebitAsync(claim.EmployeeId, claim.Id, claim.ApprovedAmount);

        return true;
    }

    private void FlagClaim(Claim claim, string reason)
    {
        claim.Status = ClaimStatus.FlaggedForReview;
        claim.IsFraudFlagged = true;
        // Basic static fraud score calculation for simple anomalies
        claim.FraudScore = 0.65m; 
        claim.ReviewNotes = $"SYSTEM FLAG: {reason}";
    }

    private bool IsCategoryEligible(ExpenseCategory submittedCategory, string planJsonArray)
    {
        if (string.IsNullOrWhiteSpace(planJsonArray)) return true; // Default wide open if empty
        try
        {
            var categories = JsonSerializer.Deserialize<string[]>(planJsonArray) ?? Array.Empty<string>();
            return Array.Exists(categories, c => string.Equals(c, submittedCategory.ToString(), StringComparison.OrdinalIgnoreCase));
        }
        catch
        {
            return true; // Fallback gracefully rather than locking out everything if json is malformed
        }
    }
}
