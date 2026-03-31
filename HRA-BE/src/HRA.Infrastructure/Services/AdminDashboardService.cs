using System.Globalization;
using System.Text;
using HRA.Application.DTOs.Admin;
using HRA.Application.Interfaces;
using HRA.Domain.Entities;
using HRA.Domain.Enums;
using HRA.Infrastructure.Data;
using HRA.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HRA.Infrastructure.Services;

public class AdminDashboardService : IAdminDashboardService
{
    private const string EmployerAdminRole = "EmployerAdmin";
    private const string PendingStatus = "Pending";
    private const string ActiveStatus = "Active";
    private const string SuspendedStatus = "Suspended";
    private const string TrialStatus = "Trial";
    private const string SystemReviewer = "SYSTEM_OCR_ENGINE";

    private readonly HraDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminDashboardService(HraDbContext dbContext, UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _userManager = userManager;
    }

    public async Task<AdminDashboardSummaryResponse> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;
        var currentMonthStart = new DateTime(utcNow.Year, utcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var employers = await _dbContext.Employers.AsNoTracking().ToListAsync(cancellationToken);
        var employees = await _dbContext.Employees.AsNoTracking().ToListAsync(cancellationToken);
        var invitations = await _dbContext.Invitations.AsNoTracking().ToListAsync(cancellationToken);
        var claims = await _dbContext.Claims.AsNoTracking().ToListAsync(cancellationToken);
        var payments = await _dbContext.Payments.AsNoTracking().ToListAsync(cancellationToken);
        var adminUsers = await _userManager.Users
            .AsNoTracking()
            .Where(user => user.EmployerId.HasValue && user.Role == EmployerAdminRole)
            .ToListAsync(cancellationToken);

        var currentStatusMap = BuildCompanyStatusMap(employers, adminUsers, employees, invitations, utcNow);
        var previousStatusMap = BuildCompanyStatusMap(
            employers.Where(item => item.CreatedAt < currentMonthStart).ToList(),
            adminUsers.Where(item => item.CreatedAt < currentMonthStart).ToList(),
            employees.Where(item => item.CreatedAt < currentMonthStart).ToList(),
            invitations.Where(item => item.SentAt < currentMonthStart).ToList(),
            currentMonthStart.AddTicks(-1));

        var totalCompanies = employers.Count;
        var activeCompanies = currentStatusMap.Values.Count(status => status == ActiveStatus);
        var totalEmployees = employees.Count;
        var totalClaims = claims.Count;
        var totalReimbursed = payments.Where(payment => payment.Status == PaymentStatus.Completed).Sum(payment => payment.Amount);
        var fraudFlags = claims.Count(IsFraudFlagged);

        var previousCompanies = employers.Count(item => item.CreatedAt < currentMonthStart);
        var previousEmployees = employees.Count(item => item.CreatedAt < currentMonthStart);
        var previousClaims = claims.Count(item => (item.SubmittedAt ?? item.CreatedAt) < currentMonthStart);
        var previousReimbursed = payments
            .Where(payment => payment.Status == PaymentStatus.Completed && (payment.CompletedAt ?? payment.CreatedAt) < currentMonthStart)
            .Sum(payment => payment.Amount);
        var previousFraudFlags = claims.Count(item => IsFraudFlagged(item) && (item.SubmittedAt ?? item.CreatedAt) < currentMonthStart);
        var previousActiveCompanies = previousStatusMap.Values.Count(status => status == ActiveStatus);

        return new AdminDashboardSummaryResponse
        {
            LastUpdated = utcNow,
            TotalCompanies = BuildMetric("Total Companies", totalCompanies, previousCompanies, "company", "building"),
            ActiveCompanies = BuildMetric("Active Companies", activeCompanies, previousActiveCompanies, "teal", "check"),
            TotalEmployees = BuildMetric("Total Employees", totalEmployees, previousEmployees, "violet", "users"),
            TotalClaims = BuildMetric("Total Claims", totalClaims, previousClaims, "blue", "file"),
            TotalReimbursed = BuildMetric("Total Reimbursed", totalReimbursed, previousReimbursed, "green", "money"),
            FraudFlags = BuildMetric("Fraud Flags", fraudFlags, previousFraudFlags, "red", "shield")
        };
    }

    public async Task<AdminGrowthResponse> GetGrowthAsync(string period, DateTime? startDate, DateTime? endDate, CancellationToken cancellationToken = default)
    {
        var normalizedPeriod = NormalizeGrowthPeriod(period, startDate, endDate);
        var utcNow = DateTime.UtcNow;
        var range = ResolveGrowthRange(normalizedPeriod, startDate, endDate, utcNow);
        var buckets = BuildGrowthBuckets(normalizedPeriod, range.Start, range.End);

        var employers = await _dbContext.Employers.AsNoTracking()
            .Where(item => item.CreatedAt >= range.Start && item.CreatedAt <= range.End)
            .ToListAsync(cancellationToken);
        var invitations = await _dbContext.Invitations.AsNoTracking()
            .Where(item => item.SentAt >= range.Start && item.SentAt <= range.End)
            .ToListAsync(cancellationToken);

        var points = buckets.Select(bucket => new AdminGrowthPointDto
        {
            Key = bucket.Key,
            Label = bucket.Label,
            Companies = employers.Count(item => item.CreatedAt >= bucket.Start && item.CreatedAt < bucket.EndExclusive),
            Employees = invitations.Count(item => item.SentAt >= bucket.Start && item.SentAt < bucket.EndExclusive),
            PeriodStart = bucket.Start,
            PeriodEnd = bucket.EndExclusive.AddTicks(-1)
        }).ToList();

        return new AdminGrowthResponse
        {
            Period = normalizedPeriod,
            StartDate = range.Start,
            EndDate = range.End,
            Points = points
        };
    }

    public async Task<AdminClaimsBreakdownResponse> GetClaimsBreakdownAsync(string period, CancellationToken cancellationToken = default)
    {
        var normalizedPeriod = NormalizeClaimsPeriod(period);
        var range = ResolveClaimsRange(normalizedPeriod, DateTime.UtcNow);
        var claims = await _dbContext.Claims.AsNoTracking()
            .Where(item => (item.SubmittedAt ?? item.CreatedAt) >= range.Start && (item.SubmittedAt ?? item.CreatedAt) <= range.End)
            .ToListAsync(cancellationToken);

        var totalClaims = claims.Count;
        var counts = ClaimBreakdownDefinitions.ToDictionary(item => item.Key, _ => 0);

        foreach (var claim in claims)
        {
            var bucket = ClassifyClaimBucket(claim);
            counts[bucket] = counts.GetValueOrDefault(bucket) + 1;
        }

        var items = ClaimBreakdownDefinitions.Select(definition =>
        {
            var count = counts.GetValueOrDefault(definition.Key);
            return new AdminClaimsBreakdownItemDto
            {
                StatusKey = definition.Key,
                Label = definition.Label,
                Count = count,
                Percentage = totalClaims == 0 ? 0 : Math.Round(count * 100m / totalClaims, 1)
            };
        }).ToList();

        return new AdminClaimsBreakdownResponse
        {
            Period = normalizedPeriod,
            TotalClaims = totalClaims,
            Items = items
        };
    }

    public async Task<AdminReimbursementsTrendResponse> GetReimbursementsTrendAsync(CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;
        var startMonth = new DateTime(utcNow.Year, utcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-11);
        var endMonthExclusive = new DateTime(utcNow.Year, utcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1);

        var payments = await _dbContext.Payments.AsNoTracking()
            .Where(item => item.Status == PaymentStatus.Completed && (item.CompletedAt ?? item.CreatedAt) >= startMonth && (item.CompletedAt ?? item.CreatedAt) < endMonthExclusive)
            .ToListAsync(cancellationToken);

        var points = Enumerable.Range(0, 12).Select(offset =>
        {
            var monthStart = startMonth.AddMonths(offset);
            var monthEnd = monthStart.AddMonths(1);
            var monthPayments = payments.Where(item =>
            {
                var date = item.CompletedAt ?? item.CreatedAt;
                return date >= monthStart && date < monthEnd;
            }).ToList();

            return new AdminReimbursementTrendPointDto
            {
                Key = monthStart.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                Label = monthStart.ToString("MMM yy", CultureInfo.InvariantCulture),
                Amount = monthPayments.Sum(item => item.Amount),
                PaymentCount = monthPayments.Count
            };
        }).ToList();

        return new AdminReimbursementsTrendResponse { Points = points };
    }

    public async Task<AdminTopCompaniesResponse> GetTopCompaniesAsync(string sortBy, CancellationToken cancellationToken = default)
    {
        var normalizedSort = NormalizeTopCompanySort(sortBy);
        var snapshots = await BuildCompanySnapshotsAsync(cancellationToken);
        var items = snapshots
            .OrderByDescending(snapshot => GetTopCompanyMetric(snapshot, normalizedSort))
            .ThenBy(snapshot => snapshot.CompanyName)
            .Take(10)
            .Select(snapshot => new AdminTopCompanyDto
            {
                CompanyId = snapshot.CompanyId,
                CompanyName = snapshot.CompanyName,
                ClaimCount = snapshot.TotalClaims,
                TotalReimbursed = snapshot.TotalReimbursed,
                EmployeeCount = snapshot.TotalEmployees,
                FraudFlags = snapshot.FraudFlags,
                MetricValue = GetTopCompanyMetric(snapshot, normalizedSort)
            })
            .ToList();

        return new AdminTopCompaniesResponse
        {
            SortBy = normalizedSort,
            Items = items
        };
    }

    public async Task<AdminCompanyListResponse> GetCompaniesAsync(string? search, string? status, string? planType, string? sortBy, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var normalizedSort = NormalizeCompanySort(sortBy);
        var safePage = page <= 0 ? 1 : page;
        var safePageSize = pageSize <= 0 ? 10 : Math.Min(pageSize, 250);

        var snapshots = await BuildCompanySnapshotsAsync(cancellationToken);
        var filtered = ApplyCompanyFilters(snapshots, search, status, planType);
        var ordered = ApplyCompanySort(filtered, normalizedSort);
        var totalCount = ordered.Count;
        var companies = ordered
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .Select(snapshot => snapshot.ToListItem())
            .ToList();

        return new AdminCompanyListResponse
        {
            TotalCount = totalCount,
            Page = safePage,
            PageSize = safePageSize,
            Companies = companies
        };
    }
    public async Task<AdminCompanyDetailResponse> GetCompanyDetailAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        var snapshot = (await BuildCompanySnapshotsAsync(cancellationToken)).FirstOrDefault(item => item.CompanyId == companyId)
            ?? throw new InvalidOperationException("Company not found.");

        var employer = await _dbContext.Employers.AsNoTracking().FirstOrDefaultAsync(item => item.Id == companyId, cancellationToken)
            ?? throw new InvalidOperationException("Company not found.");
        var adminUser = await _userManager.Users.AsNoTracking()
            .Where(item => item.EmployerId == companyId && item.Role == EmployerAdminRole)
            .OrderBy(item => item.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
        var plan = await _dbContext.HraPlans.AsNoTracking()
            .Where(item => item.EmployerId == companyId)
            .OrderByDescending(item => item.IsActive)
            .ThenByDescending(item => item.PlanEndDate)
            .FirstOrDefaultAsync(cancellationToken);

        return new AdminCompanyDetailResponse
        {
            CompanyId = employer.Id,
            CompanyName = employer.CompanyName,
            Ein = employer.EIN,
            Status = snapshot.Status,
            PlanType = snapshot.PlanType,
            JoinedDate = employer.CreatedAt,
            Address = employer.Address,
            City = employer.City,
            State = employer.State,
            ZipCode = employer.ZipCode,
            AdminName = adminUser is null ? "Unassigned" : FormatName(adminUser.FirstName, adminUser.LastName),
            AdminEmail = adminUser?.Email ?? employer.ContactEmail,
            Overview = new AdminCompanyOverviewDto
            {
                TotalEmployees = snapshot.TotalEmployees,
                TotalClaims = snapshot.TotalClaims,
                TotalReimbursed = snapshot.TotalReimbursed,
                PoolBalance = snapshot.PoolBalance
            },
            Plan = new AdminCompanyPlanDto
            {
                PlanName = plan?.PlanName ?? "No active plan",
                PlanType = plan?.PlanType.ToString() ?? snapshot.PlanType,
                MonthlyContributionSingle = plan?.MonthlyContributionSingle ?? 0,
                MonthlyContributionFamily = plan?.MonthlyContributionFamily ?? 0,
                AnnualCapSingle = plan?.AnnualCapSingle ?? 0,
                AnnualCapFamily = plan?.AnnualCapFamily ?? 0,
                PlanStartDate = plan?.PlanStartDate,
                PlanEndDate = plan?.PlanEndDate,
                IsActive = plan?.IsActive ?? false
            },
            RecentActivities = await BuildRecentActivitiesAsync(companyId, cancellationToken)
        };
    }

    public async Task<AdminCompanyEmployeeListResponse> GetCompanyEmployeesAsync(Guid companyId, string? search, CancellationToken cancellationToken = default)
    {
        var employees = await _dbContext.Employees.AsNoTracking()
            .Where(item => item.EmployerId == companyId)
            .OrderBy(item => item.FirstName)
            .ThenBy(item => item.LastName)
            .ToListAsync(cancellationToken);

        var balances = await _dbContext.HraBalances.AsNoTracking()
            .Where(item => item.EmployerId == companyId)
            .ToListAsync(cancellationToken);
        var claims = await _dbContext.Claims.AsNoTracking()
            .Where(item => item.EmployerId == companyId)
            .ToListAsync(cancellationToken);

        var rows = employees.Select(employee =>
        {
            var balance = balances.Where(item => item.EmployeeId == employee.Id).OrderByDescending(item => item.PlanYear).FirstOrDefault();
            return new AdminCompanyEmployeeRowDto
            {
                EmployeeId = employee.Id,
                FullName = FormatName(employee.FirstName, employee.LastName),
                EmailMasked = MaskEmail(employee.WorkEmail, employee.Email, employee.PersonalEmail),
                Status = employee.Status.ToString(),
                ClaimsCount = claims.Count(item => item.EmployeeId == employee.Id),
                HraUsed = balance?.AmountUsed ?? 0,
                JoinedDate = employee.OnboardedAt ?? employee.WorkStartDate ?? employee.CreatedAt,
                Department = employee.Department,
                EmploymentType = employee.EmploymentType.ToString()
            };
        }).ToList();

        if (!string.IsNullOrWhiteSpace(search))
        {
            rows = rows.Where(item =>
                    item.FullName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    item.EmailMasked.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    item.Department.Contains(search, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return new AdminCompanyEmployeeListResponse
        {
            CompanyId = companyId,
            TotalCount = rows.Count,
            Employees = rows
        };
    }

    public async Task<AdminCompanyClaimListResponse> GetCompanyClaimsAsync(Guid companyId, string? status, string? sortBy, CancellationToken cancellationToken = default)
    {
        var normalizedSort = NormalizeCompanyClaimSort(sortBy);
        var claims = await _dbContext.Claims.AsNoTracking()
            .Where(item => item.EmployerId == companyId)
            .OrderByDescending(item => item.SubmittedAt ?? item.CreatedAt)
            .ToListAsync(cancellationToken);
        var employees = await _dbContext.Employees.AsNoTracking()
            .Where(item => item.EmployerId == companyId)
            .ToDictionaryAsync(item => item.Id, cancellationToken);

        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "all", StringComparison.OrdinalIgnoreCase))
        {
            claims = claims.Where(item => string.Equals(item.Status.ToString(), status, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        claims = normalizedSort switch
        {
            "amount" => claims.OrderByDescending(item => item.ClaimedAmount).ToList(),
            _ => claims.OrderByDescending(item => item.SubmittedAt ?? item.CreatedAt).ToList()
        };

        var rows = claims.Select(claim => new AdminCompanyClaimRowDto
        {
            ClaimId = claim.Id,
            ClaimNumber = claim.ClaimNumber,
            EmployeeName = employees.TryGetValue(claim.EmployeeId, out var employee) ? FormatName(employee.FirstName, employee.LastName) : "Unknown employee",
            Amount = claim.PaidAmount > 0 ? claim.PaidAmount : (claim.ApprovedAmount > 0 ? claim.ApprovedAmount : claim.ClaimedAmount),
            Status = claim.Status.ToString(),
            DateSubmitted = claim.SubmittedAt ?? claim.CreatedAt,
            DateResolved = claim.PaidAt ?? claim.ReviewedAt,
            IsFraudFlagged = IsFraudFlagged(claim)
        }).ToList();

        return new AdminCompanyClaimListResponse
        {
            CompanyId = companyId,
            TotalCount = rows.Count,
            Claims = rows
        };
    }

    public async Task<AdminCompanyPaymentListResponse> GetCompanyPaymentsAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        var payments = await _dbContext.Payments.AsNoTracking()
            .Where(item => item.Claim.EmployerId == companyId)
            .Include(item => item.Claim)
            .ToListAsync(cancellationToken);
        var employees = await _dbContext.Employees.AsNoTracking()
            .Where(item => item.EmployerId == companyId)
            .ToDictionaryAsync(item => item.Id, cancellationToken);

        var rows = payments
            .OrderByDescending(item => item.CompletedAt ?? item.InitiatedAt ?? item.CreatedAt)
            .Select(payment => new AdminCompanyPaymentRowDto
            {
                Date = payment.CompletedAt ?? payment.InitiatedAt ?? payment.CreatedAt,
                EmployeeName = employees.TryGetValue(payment.Claim.EmployeeId, out var employee) ? FormatName(employee.FirstName, employee.LastName) : "Unknown employee",
                Amount = payment.Amount,
                Status = payment.Status.ToString(),
                StripeIdMasked = MaskPaymentReference(payment.PaymentReference)
            })
            .ToList();

        return new AdminCompanyPaymentListResponse
        {
            CompanyId = companyId,
            TotalCount = rows.Count,
            Payments = rows
        };
    }

    public async Task<AdminCompanyAnalyticsResponse> GetCompanyAnalyticsAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;
        var claims = await _dbContext.Claims.AsNoTracking()
            .Where(item => item.EmployerId == companyId)
            .ToListAsync(cancellationToken);
        var balances = await _dbContext.HraBalances.AsNoTracking()
            .Where(item => item.EmployerId == companyId)
            .ToListAsync(cancellationToken);
        var employees = await _dbContext.Employees.AsNoTracking()
            .Where(item => item.EmployerId == companyId)
            .ToListAsync(cancellationToken);

        var claimsTrend = Enumerable.Range(0, 6).Select(offset =>
        {
            var monthStart = new DateTime(utcNow.Year, utcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-(5 - offset));
            var monthEnd = monthStart.AddMonths(1);
            var count = claims.Count(item => (item.SubmittedAt ?? item.CreatedAt) >= monthStart && (item.SubmittedAt ?? item.CreatedAt) < monthEnd);
            return new AdminAnalyticsPointDto
            {
                Label = monthStart.ToString("MMM", CultureInfo.InvariantCulture),
                Value = count
            };
        }).ToList();

        var categoryGroups = claims
            .GroupBy(item => item.ExpenseCategory.ToString())
            .Select(group => new AdminAnalyticsBreakdownItemDto
            {
                Label = group.Key,
                Count = group.Count(),
                Percentage = claims.Count == 0 ? 0 : Math.Round(group.Count() * 100m / claims.Count, 1)
            })
            .OrderByDescending(item => item.Count)
            .Take(6)
            .ToList();

        var utilization = employees.Select(employee =>
        {
            var balance = balances.Where(item => item.EmployeeId == employee.Id).OrderByDescending(item => item.PlanYear).FirstOrDefault();
            var annualLimit = balance?.AnnualLimit ?? 0;
            var amountUsed = balance?.AmountUsed ?? 0;
            return new AdminEmployeeUtilizationDto
            {
                EmployeeName = FormatName(employee.FirstName, employee.LastName),
                UsedAmount = amountUsed,
                AnnualLimit = annualLimit,
                UtilizationRate = annualLimit == 0 ? 0 : Math.Round(amountUsed / annualLimit * 100m, 1)
            };
        }).OrderByDescending(item => item.UtilizationRate).Take(8).ToList();

        return new AdminCompanyAnalyticsResponse
        {
            ClaimsTrend = claimsTrend,
            CategoryBreakdown = categoryGroups,
            Utilization = utilization
        };
    }
    public async Task<AdminPlatformEmployeeListResponse> GetEmployeesAsync(string? search, Guid? companyId, string? status, string? employmentType, DateTime? startDate, DateTime? endDate, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var safePage = page <= 0 ? 1 : page;
        var safePageSize = pageSize <= 0 ? 10 : Math.Min(pageSize, 250);

        var employers = await _dbContext.Employers.AsNoTracking()
            .OrderBy(item => item.CompanyName)
            .ToListAsync(cancellationToken);
        var invitations = await _dbContext.Invitations.AsNoTracking().ToListAsync(cancellationToken);
        var employees = await _dbContext.Employees.AsNoTracking().ToListAsync(cancellationToken);
        var claims = await _dbContext.Claims.AsNoTracking().ToListAsync(cancellationToken);

        var employeeByInvitationId = employees
            .Where(item => item.InvitationId.HasValue)
            .GroupBy(item => item.InvitationId!.Value)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(item => item.CreatedAt).First());
        var employerMap = employers.ToDictionary(item => item.Id);

        var rows = invitations.Select(invitation =>
        {
            employeeByInvitationId.TryGetValue(invitation.Id, out var employee);
            employerMap.TryGetValue(invitation.EmployerId, out var employer);

            return new PlatformEmployeeProjection
            {
                EmployerId = invitation.EmployerId,
                InvitationId = invitation.Id,
                EmployeeId = employee?.Id,
                EmployeeName = string.IsNullOrWhiteSpace(invitation.EmployeeName)
                    ? (employee is null ? "Pending employee" : FormatName(employee.FirstName, employee.LastName))
                    : invitation.EmployeeName,
                Email = invitation.EmployeeEmail,
                CompanyName = employer?.CompanyName ?? "Unknown company",
                Department = invitation.Department,
                EmploymentType = invitation.EmploymentType.ToString(),
                InvitationStatus = invitation.Status.ToString(),
                AccountStatus = employee is null ? (invitation.Status == InvitationStatus.Accepted ? "Never Activated" : "Inactive") : employee.Status.ToString(),
                DateInvited = invitation.SentAt,
                DateAcceptedOrExpired = invitation.Status switch
                {
                    InvitationStatus.Accepted => invitation.AcceptedAt,
                    InvitationStatus.Expired => invitation.TokenExpiresAt,
                    InvitationStatus.Cancelled => invitation.CancelledAt,
                    _ => null
                },
                ClaimsCount = employee is null ? 0 : claims.Count(item => item.EmployeeId == employee.Id),
                CanResend = invitation.Status == InvitationStatus.Expired
            };
        }).ToList();

        if (!string.IsNullOrWhiteSpace(search))
        {
            rows = rows.Where(item =>
                    item.EmployeeName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    item.Email.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    item.CompanyName.Contains(search, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (companyId.HasValue)
        {
            rows = rows.Where(item => item.EmployerId == companyId.Value).ToList();
        }

        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "all", StringComparison.OrdinalIgnoreCase))
        {
            rows = rows.Where(item => string.Equals(item.InvitationStatus, status, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(employmentType) && !string.Equals(employmentType, "all", StringComparison.OrdinalIgnoreCase))
        {
            rows = rows.Where(item => string.Equals(item.EmploymentType, employmentType, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        if (startDate.HasValue)
        {
            rows = rows.Where(item => item.DateInvited >= startDate.Value).ToList();
        }

        if (endDate.HasValue)
        {
            rows = rows.Where(item => item.DateInvited <= endDate.Value).ToList();
        }

        var totalCount = rows.Count;
        var pagedRows = rows
            .OrderByDescending(item => item.DateInvited)
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .Select(item => new AdminPlatformEmployeeRowDto
            {
                InvitationId = item.InvitationId,
                EmployeeId = item.EmployeeId,
                EmployeeName = item.EmployeeName,
                EmailMasked = MaskEmail(item.Email),
                CompanyName = item.CompanyName,
                Department = item.Department,
                EmploymentType = item.EmploymentType,
                InvitationStatus = item.InvitationStatus,
                AccountStatus = item.AccountStatus,
                DateInvited = item.DateInvited,
                DateAcceptedOrExpired = item.DateAcceptedOrExpired,
                ClaimsCount = item.ClaimsCount,
                CanResend = item.CanResend
            })
            .ToList();

        return new AdminPlatformEmployeeListResponse
        {
            TotalCount = totalCount,
            Page = safePage,
            PageSize = safePageSize,
            Companies = employers.Select(item => new AdminCompanyFilterOptionDto
            {
                CompanyId = item.Id,
                CompanyName = item.CompanyName
            }).ToList(),
            Employees = pagedRows
        };
    }

    public async Task SuspendCompanyAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        var companyExists = await _dbContext.Employers.AnyAsync(item => item.Id == companyId, cancellationToken);
        if (!companyExists)
        {
            throw new InvalidOperationException("Company not found.");
        }

        var adminUsers = await _userManager.Users.Where(item => item.EmployerId == companyId && item.Role == EmployerAdminRole).ToListAsync(cancellationToken);
        foreach (var adminUser in adminUsers)
        {
            adminUser.IsActive = false;
            await _userManager.UpdateAsync(adminUser);
        }

        var employees = await _dbContext.Employees.Where(item => item.EmployerId == companyId).ToListAsync(cancellationToken);
        foreach (var employee in employees)
        {
            employee.IsActive = false;
            employee.Status = EmployeeAccountStatus.Suspended;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ActivateCompanyAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        var companyExists = await _dbContext.Employers.AnyAsync(item => item.Id == companyId, cancellationToken);
        if (!companyExists)
        {
            throw new InvalidOperationException("Company not found.");
        }

        var adminUsers = await _userManager.Users.Where(item => item.EmployerId == companyId && item.Role == EmployerAdminRole).ToListAsync(cancellationToken);
        foreach (var adminUser in adminUsers)
        {
            if (adminUser.EmailConfirmed)
            {
                adminUser.IsActive = true;
                await _userManager.UpdateAsync(adminUser);
            }
        }

        var employees = await _dbContext.Employees.Where(item => item.EmployerId == companyId).ToListAsync(cancellationToken);
        foreach (var employee in employees)
        {
            employee.IsActive = true;
            if (employee.Status == EmployeeAccountStatus.Suspended || employee.Status == EmployeeAccountStatus.Inactive)
            {
                employee.Status = EmployeeAccountStatus.Active;
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<string> ExportCompaniesCsvAsync(string? search, string? status, string? planType, string? sortBy, CancellationToken cancellationToken = default)
    {
        var snapshots = ApplyCompanySort(
            ApplyCompanyFilters(await BuildCompanySnapshotsAsync(cancellationToken), search, status, planType),
            NormalizeCompanySort(sortBy));

        var builder = new StringBuilder();
        builder.AppendLine("Company Name,EIN,Status,Plan Type,Total Employees,Active Employees,Pending Employees,Total Claims,Approved Claims,Pending Claims,Denied Claims,Total Reimbursed,This Month Reimbursed,Pool Balance,Fraud Flags,Joined Date");

        foreach (var snapshot in snapshots)
        {
            builder.AppendLine(string.Join(',', new[]
            {
                Csv(snapshot.CompanyName),
                Csv(snapshot.Ein),
                Csv(snapshot.Status),
                Csv(snapshot.PlanType),
                snapshot.TotalEmployees.ToString(CultureInfo.InvariantCulture),
                snapshot.ActiveEmployees.ToString(CultureInfo.InvariantCulture),
                snapshot.PendingEmployees.ToString(CultureInfo.InvariantCulture),
                snapshot.TotalClaims.ToString(CultureInfo.InvariantCulture),
                snapshot.ApprovedClaims.ToString(CultureInfo.InvariantCulture),
                snapshot.PendingClaims.ToString(CultureInfo.InvariantCulture),
                snapshot.DeniedClaims.ToString(CultureInfo.InvariantCulture),
                snapshot.TotalReimbursed.ToString("0.00", CultureInfo.InvariantCulture),
                snapshot.ThisMonthReimbursed.ToString("0.00", CultureInfo.InvariantCulture),
                snapshot.PoolBalance.ToString("0.00", CultureInfo.InvariantCulture),
                snapshot.FraudFlags.ToString(CultureInfo.InvariantCulture),
                snapshot.JoinedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            }));
        }

        return builder.ToString();
    }

    public async Task<string> ExportEmployeesCsvAsync(string? search, Guid? companyId, string? status, string? employmentType, DateTime? startDate, DateTime? endDate, CancellationToken cancellationToken = default)
    {
        var result = await GetEmployeesAsync(search, companyId, status, employmentType, startDate, endDate, 1, 100000, cancellationToken);
        var builder = new StringBuilder();
        builder.AppendLine("Employee Name,Email,Company,Department,Employment Type,Invitation Status,Account Status,Date Invited,Date Accepted Or Expired,Claims Count");

        foreach (var employee in result.Employees)
        {
            builder.AppendLine(string.Join(',', new[]
            {
                Csv(employee.EmployeeName),
                Csv(employee.EmailMasked),
                Csv(employee.CompanyName),
                Csv(employee.Department),
                Csv(employee.EmploymentType),
                Csv(employee.InvitationStatus),
                Csv(employee.AccountStatus),
                employee.DateInvited.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                employee.DateAcceptedOrExpired?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty,
                employee.ClaimsCount.ToString(CultureInfo.InvariantCulture)
            }));
        }

        return builder.ToString();
    }
    private async Task<List<CompanySnapshot>> BuildCompanySnapshotsAsync(CancellationToken cancellationToken)
    {
        var utcNow = DateTime.UtcNow;
        var currentMonthStart = new DateTime(utcNow.Year, utcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var employers = await _dbContext.Employers.AsNoTracking().OrderBy(item => item.CompanyName).ToListAsync(cancellationToken);
        var employees = await _dbContext.Employees.AsNoTracking().ToListAsync(cancellationToken);
        var invitations = await _dbContext.Invitations.AsNoTracking().ToListAsync(cancellationToken);
        var claims = await _dbContext.Claims.AsNoTracking().ToListAsync(cancellationToken);
        var payments = await _dbContext.Payments.AsNoTracking().ToListAsync(cancellationToken);
        var balances = await _dbContext.HraBalances.AsNoTracking().ToListAsync(cancellationToken);
        var plans = await _dbContext.HraPlans.AsNoTracking().ToListAsync(cancellationToken);
        var adminUsers = await _userManager.Users.AsNoTracking()
            .Where(item => item.EmployerId.HasValue && item.Role == EmployerAdminRole)
            .ToListAsync(cancellationToken);

        var employeesByEmployer = employees.GroupBy(item => item.EmployerId).ToDictionary(group => group.Key, group => group.ToList());
        var invitationsByEmployer = invitations.GroupBy(item => item.EmployerId).ToDictionary(group => group.Key, group => group.ToList());
        var claimsByEmployer = claims.GroupBy(item => item.EmployerId).ToDictionary(group => group.Key, group => group.ToList());
        var plansByEmployer = plans.GroupBy(item => item.EmployerId).ToDictionary(group => group.Key, group => group.OrderByDescending(item => item.PlanEndDate).ToList());
        var balancesByEmployer = balances.GroupBy(item => item.EmployerId).ToDictionary(group => group.Key, group => group.ToList());
        var adminUsersByEmployer = adminUsers.Where(item => item.EmployerId.HasValue)
            .GroupBy(item => item.EmployerId!.Value)
            .ToDictionary(group => group.Key, group => group.OrderBy(item => item.CreatedAt).ToList());
        var claimLookup = claims.ToDictionary(item => item.Id);
        var paymentsByEmployer = payments
            .Where(item => claimLookup.ContainsKey(item.ClaimId))
            .GroupBy(item => claimLookup[item.ClaimId].EmployerId)
            .ToDictionary(group => group.Key, group => group.ToList());

        return employers.Select(employer =>
        {
            var companyEmployees = employeesByEmployer.GetValueOrDefault(employer.Id) ?? new List<Employee>();
            var companyInvitations = invitationsByEmployer.GetValueOrDefault(employer.Id) ?? new List<Invitation>();
            var companyClaims = claimsByEmployer.GetValueOrDefault(employer.Id) ?? new List<Claim>();
            var companyPlans = plansByEmployer.GetValueOrDefault(employer.Id) ?? new List<HraPlan>();
            var companyBalances = balancesByEmployer.GetValueOrDefault(employer.Id) ?? new List<HraBalance>();
            var companyAdmins = adminUsersByEmployer.GetValueOrDefault(employer.Id) ?? new List<ApplicationUser>();
            var companyPayments = paymentsByEmployer.GetValueOrDefault(employer.Id) ?? new List<Payment>();

            var activePlan = companyPlans.OrderByDescending(item => item.IsActive).ThenByDescending(item => item.PlanEndDate).FirstOrDefault();
            var status = ResolveCompanyStatus(employer, companyAdmins, companyEmployees, companyInvitations, utcNow);
            var pendingInvitations = companyInvitations.Count(item => item.Status == InvitationStatus.Pending);
            var completedPayments = companyPayments.Where(item => item.Status == PaymentStatus.Completed).ToList();
            var annualLimit = companyBalances.Sum(item => item.AnnualLimit);
            var availableBalance = companyBalances.Sum(item => item.AmountAvailable);

            return new CompanySnapshot
            {
                CompanyId = employer.Id,
                CompanyName = employer.CompanyName,
                Ein = employer.EIN,
                Status = status,
                PlanType = activePlan?.PlanType.ToString() ?? "Unassigned",
                TotalEmployees = companyEmployees.Count + pendingInvitations,
                ActiveEmployees = companyEmployees.Count(item => item.IsActive && item.Status == EmployeeAccountStatus.Active),
                PendingEmployees = pendingInvitations,
                TotalClaims = companyClaims.Count,
                ApprovedClaims = companyClaims.Count(IsApprovedClaim),
                PendingClaims = companyClaims.Count(IsPendingClaim),
                DeniedClaims = companyClaims.Count(item => item.Status == ClaimStatus.Denied),
                TotalReimbursed = completedPayments.Sum(item => item.Amount),
                ThisMonthReimbursed = completedPayments.Sum(item =>
                {
                    var date = item.CompletedAt ?? item.CreatedAt;
                    return date >= currentMonthStart ? item.Amount : 0;
                }),
                PoolBalance = availableBalance,
                PoolAvailableRatio = annualLimit <= 0 ? 0 : Math.Round(availableBalance / annualLimit, 4),
                FraudFlags = companyClaims.Count(IsFraudFlagged),
                JoinedDate = employer.CreatedAt,
                DaysSinceJoined = Math.Max(0, (utcNow.Date - employer.CreatedAt.Date).Days)
            };
        }).ToList();
    }

    private async Task<IReadOnlyList<AdminCompanyActivityDto>> BuildRecentActivitiesAsync(Guid companyId, CancellationToken cancellationToken)
    {
        var employees = await _dbContext.Employees.AsNoTracking()
            .Where(item => item.EmployerId == companyId)
            .ToListAsync(cancellationToken);
        var invitations = await _dbContext.Invitations.AsNoTracking()
            .Where(item => item.EmployerId == companyId)
            .ToListAsync(cancellationToken);
        var claims = await _dbContext.Claims.AsNoTracking()
            .Where(item => item.EmployerId == companyId)
            .ToListAsync(cancellationToken);
        var payments = await _dbContext.Payments.AsNoTracking()
            .Where(item => item.Claim.EmployerId == companyId)
            .Include(item => item.Claim)
            .ToListAsync(cancellationToken);

        var activities = new List<AdminCompanyActivityDto>();

        activities.AddRange(invitations.Select(invitation => new AdminCompanyActivityDto
        {
            Type = "invitation",
            Title = "Invitation sent",
            Detail = $"Invitation sent to {invitation.EmployeeName}",
            Timestamp = invitation.SentAt
        }));

        activities.AddRange(employees.Select(employee => new AdminCompanyActivityDto
        {
            Type = "employee",
            Title = "Employee joined",
            Detail = $"{FormatName(employee.FirstName, employee.LastName)} joined the plan",
            Timestamp = employee.OnboardedAt ?? employee.CreatedAt
        }));

        activities.AddRange(claims.Select(claim => new AdminCompanyActivityDto
        {
            Type = "claim",
            Title = claim.Status == ClaimStatus.Denied ? "Claim denied" : "Claim submitted",
            Detail = $"{claim.ClaimNumber} for {claim.ClaimedAmount.ToString("C0", CultureInfo.GetCultureInfo("en-US"))}",
            Timestamp = claim.PaidAt ?? claim.ReviewedAt ?? claim.SubmittedAt ?? claim.CreatedAt
        }));

        activities.AddRange(payments.Select(payment => new AdminCompanyActivityDto
        {
            Type = "payment",
            Title = payment.Status == PaymentStatus.Completed ? "Payment completed" : "Payment updated",
            Detail = $"{payment.Amount.ToString("C0", CultureInfo.GetCultureInfo("en-US"))} via {MaskPaymentReference(payment.PaymentReference)}",
            Timestamp = payment.CompletedAt ?? payment.InitiatedAt ?? payment.CreatedAt
        }));

        return activities.OrderByDescending(item => item.Timestamp).Take(5).ToList();
    }

    private static Dictionary<Guid, string> BuildCompanyStatusMap(
        IReadOnlyList<Employer> employers,
        IReadOnlyList<ApplicationUser> adminUsers,
        IReadOnlyList<Employee> employees,
        IReadOnlyList<Invitation> invitations,
        DateTime asOf)
    {
        var adminsByEmployer = adminUsers.Where(item => item.EmployerId.HasValue)
            .GroupBy(item => item.EmployerId!.Value)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<ApplicationUser>)group.ToList());
        var employeesByEmployer = employees.GroupBy(item => item.EmployerId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<Employee>)group.ToList());
        var invitationsByEmployer = invitations.GroupBy(item => item.EmployerId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<Invitation>)group.ToList());

        return employers.ToDictionary(
            employer => employer.Id,
            employer => ResolveCompanyStatus(
                employer,
                adminsByEmployer.GetValueOrDefault(employer.Id) ?? Array.Empty<ApplicationUser>(),
                employeesByEmployer.GetValueOrDefault(employer.Id) ?? Array.Empty<Employee>(),
                invitationsByEmployer.GetValueOrDefault(employer.Id) ?? Array.Empty<Invitation>(),
                asOf));
    }

    private static List<CompanySnapshot> ApplyCompanyFilters(IEnumerable<CompanySnapshot> snapshots, string? search, string? status, string? planType)
    {
        var filtered = snapshots;

        if (!string.IsNullOrWhiteSpace(search))
        {
            filtered = filtered.Where(item =>
                item.CompanyName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.Ein.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "all", StringComparison.OrdinalIgnoreCase))
        {
            filtered = filtered.Where(item => string.Equals(item.Status, status, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(planType) && !string.Equals(planType, "all", StringComparison.OrdinalIgnoreCase))
        {
            filtered = filtered.Where(item => string.Equals(item.PlanType, planType, StringComparison.OrdinalIgnoreCase));
        }

        return filtered.ToList();
    }

    private static List<CompanySnapshot> ApplyCompanySort(IEnumerable<CompanySnapshot> snapshots, string sortBy)
    {
        return sortBy switch
        {
            "oldest" => snapshots.OrderBy(item => item.JoinedDate).ToList(),
            "claims" => snapshots.OrderByDescending(item => item.TotalClaims).ThenBy(item => item.CompanyName).ToList(),
            "employees" => snapshots.OrderByDescending(item => item.TotalEmployees).ThenBy(item => item.CompanyName).ToList(),
            _ => snapshots.OrderByDescending(item => item.JoinedDate).ToList()
        };
    }

    private static AdminMetricDto BuildMetric(string label, decimal currentValue, decimal previousValue, string accentKey, string iconKey)
    {
        var changePercent = CalculateChangePercent(currentValue, previousValue);
        return new AdminMetricDto
        {
            Label = label,
            Value = currentValue,
            ChangePercent = Math.Abs(changePercent),
            TrendUp = currentValue >= previousValue,
            AccentKey = accentKey,
            IconKey = iconKey
        };
    }

    private static decimal CalculateChangePercent(decimal currentValue, decimal previousValue)
    {
        if (previousValue <= 0)
        {
            return currentValue > 0 ? 100 : 0;
        }

        return Math.Round((currentValue - previousValue) / previousValue * 100m, 1);
    }

    private static (DateTime Start, DateTime End) ResolveClaimsRange(string period, DateTime utcNow)
    {
        var monthStart = new DateTime(utcNow.Year, utcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        return period switch
        {
            "quarter" => (monthStart.AddMonths(-2), utcNow),
            "year" => (new DateTime(utcNow.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc), utcNow),
            "all" => (DateTime.UtcNow.AddYears(-10), utcNow),
            _ => (monthStart, utcNow)
        };
    }

    private static string NormalizeClaimsPeriod(string? period)
    {
        if (string.IsNullOrWhiteSpace(period))
        {
            return "month";
        }

        return period.Trim().ToLowerInvariant() switch
        {
            "month" => "month",
            "quarter" => "quarter",
            "year" => "year",
            "all" => "all",
            _ => "month"
        };
    }

    private static string NormalizeTopCompanySort(string? sortBy)
    {
        if (string.IsNullOrWhiteSpace(sortBy))
        {
            return "claims";
        }

        return sortBy.Trim().ToLowerInvariant() switch
        {
            "reimbursed" => "reimbursed",
            "employees" => "employees",
            "fraud" => "fraud",
            _ => "claims"
        };
    }

    private static string NormalizeCompanySort(string? sortBy)
    {
        if (string.IsNullOrWhiteSpace(sortBy))
        {
            return "newest";
        }

        return sortBy.Trim().ToLowerInvariant() switch
        {
            "oldest" => "oldest",
            "claims" => "claims",
            "employees" => "employees",
            _ => "newest"
        };
    }

    private static string NormalizeCompanyClaimSort(string? sortBy)
    {
        if (string.IsNullOrWhiteSpace(sortBy))
        {
            return "date";
        }

        return sortBy.Trim().ToLowerInvariant() == "amount" ? "amount" : "date";
    }

    private static string NormalizeGrowthPeriod(string? period, DateTime? startDate, DateTime? endDate)
    {
        if (startDate.HasValue && endDate.HasValue)
        {
            return "custom";
        }

        if (string.IsNullOrWhiteSpace(period))
        {
            return "month";
        }

        return period.Trim().ToLowerInvariant() switch
        {
            "week" => "week",
            "month" => "month",
            "year" => "year",
            _ => "month"
        };
    }

    private static bool IsPendingClaim(Claim claim)
    {
        return claim.Status is ClaimStatus.Submitted or ClaimStatus.UnderReview or ClaimStatus.FlaggedForReview or ClaimStatus.Appealed;
    }

    private static bool IsApprovedClaim(Claim claim)
    {
        return claim.Status is ClaimStatus.Approved or ClaimStatus.PaymentPending or ClaimStatus.PaymentCompleted;
    }

    private static bool IsFraudFlagged(Claim claim)
    {
        return claim.IsFraudFlagged || (claim.FraudScore ?? 0m) >= 0.70m;
    }

    private static decimal GetTopCompanyMetric(CompanySnapshot snapshot, string sortBy)
    {
        return sortBy switch
        {
            "reimbursed" => snapshot.TotalReimbursed,
            "employees" => snapshot.TotalEmployees,
            "fraud" => snapshot.FraudFlags,
            _ => snapshot.TotalClaims
        };
    }

    private static string ResolveCompanyStatus(
        Employer employer,
        IReadOnlyList<ApplicationUser> adminUsers,
        IReadOnlyList<Employee> employees,
        IReadOnlyList<Invitation> invitations,
        DateTime utcNow)
    {
        if (adminUsers.Count == 0 || adminUsers.All(item => !item.EmailConfirmed))
        {
            return PendingStatus;
        }

        if (adminUsers.Any() && adminUsers.All(item => !item.IsActive) && (employees.Count > 0 || invitations.Count > 0))
        {
            return SuspendedStatus;
        }

        if (employer.CreatedAt >= utcNow.AddDays(-30) && employees.Count == 0)
        {
            return TrialStatus;
        }

        return ActiveStatus;
    }

    private static string ClassifyClaimBucket(Claim claim)
    {
        if (IsFraudFlagged(claim))
        {
            return "fraudFlagged";
        }

        if (claim.Status == ClaimStatus.Denied)
        {
            return "denied";
        }

        if (claim.Status == ClaimStatus.PaymentPending)
        {
            return "paymentPending";
        }

        if (IsApprovedClaim(claim))
        {
            return IsAutoApproved(claim) ? "autoApproved" : "manuallyApproved";
        }

        return "pendingReview";
    }

    private static bool IsAutoApproved(Claim claim)
    {
        return string.Equals(claim.ReviewedBy, SystemReviewer, StringComparison.OrdinalIgnoreCase) ||
               (!string.IsNullOrWhiteSpace(claim.ReviewNotes) && claim.ReviewNotes.Contains("AUTO-APPROVED", StringComparison.OrdinalIgnoreCase));
    }

    private static string FormatName(string? firstName, string? lastName)
    {
        return string.Join(' ', new[] { firstName?.Trim(), lastName?.Trim() }.Where(item => !string.IsNullOrWhiteSpace(item)));
    }

    private static string MaskEmail(params string?[] candidates)
    {
        var email = candidates.FirstOrDefault(item => !string.IsNullOrWhiteSpace(item))?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            return email;
        }

        var parts = email.Split('@', 2);
        var local = parts[0];
        if (local.Length <= 2)
        {
            return $"{local[0]}*@{parts[1]}";
        }

        return $"{local[..2]}**@{parts[1]}";
    }

    private static string MaskPaymentReference(string? paymentReference)
    {
        if (string.IsNullOrWhiteSpace(paymentReference))
        {
            return "N/A";
        }

        return paymentReference.Length <= 4 ? "****" : $"****{paymentReference[^4..]}";
    }

    private static string Csv(string? value)
    {
        var sanitized = value?.Replace("\r", " ").Replace("\n", " ") ?? string.Empty;
        return $"\"{sanitized.Replace("\"", "\"\"")}\"";
    }

    private static (DateTime Start, DateTime End) ResolveGrowthRange(string period, DateTime? startDate, DateTime? endDate, DateTime utcNow)
    {
        return period switch
        {
            "week" => (StartOfWeek(utcNow), utcNow),
            "year" => (new DateTime(utcNow.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc), utcNow),
            "custom" => ((startDate ?? utcNow.AddDays(-6)).Date, (endDate ?? utcNow).Date.AddDays(1).AddTicks(-1)),
            _ => (new DateTime(utcNow.Year, utcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc), utcNow)
        };
    }

    private static IReadOnlyList<TimeBucket> BuildGrowthBuckets(string period, DateTime rangeStart, DateTime rangeEnd)
    {
        if (period == "year")
        {
            return Enumerable.Range(0, 12)
                .Select(offset => new DateTime(rangeStart.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(offset))
                .Where(item => item <= rangeEnd)
                .Select(item => new TimeBucket(
                    item.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                    item.ToString("MMM", CultureInfo.InvariantCulture),
                    item,
                    item.AddMonths(1)))
                .ToList();
        }

        if (period == "week")
        {
            return Enumerable.Range(0, 7)
                .Select(offset => rangeStart.Date.AddDays(offset))
                .Where(item => item <= rangeEnd.Date)
                .Select(item => new TimeBucket(
                    item.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    item.ToString("ddd", CultureInfo.InvariantCulture),
                    item,
                    item.AddDays(1)))
                .ToList();
        }

        if (period == "custom")
        {
            var totalDays = Math.Max(1, (rangeEnd.Date - rangeStart.Date).Days + 1);
            if (totalDays <= 31)
            {
                return Enumerable.Range(0, totalDays)
                    .Select(offset => rangeStart.Date.AddDays(offset))
                    .Select(item => new TimeBucket(
                        item.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                        item.ToString("dd MMM", CultureInfo.InvariantCulture),
                        item,
                        item.AddDays(1)))
                    .ToList();
            }
        }

        var bucketStart = new DateTime(rangeStart.Year, rangeStart.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var buckets = new List<TimeBucket>();
        var weekIndex = 1;

        while (bucketStart <= rangeEnd)
        {
            var next = bucketStart.AddDays(7);
            buckets.Add(new TimeBucket(
                $"week-{weekIndex}",
                $"Week {weekIndex}",
                bucketStart,
                next));
            bucketStart = next;
            weekIndex++;
        }

        return buckets;
    }

    private static DateTime StartOfWeek(DateTime date)
    {
        var offset = ((int)date.DayOfWeek + 6) % 7;
        return date.Date.AddDays(-offset);
    }

    private static readonly IReadOnlyList<(string Key, string Label)> ClaimBreakdownDefinitions = new List<(string Key, string Label)>
    {
        ("autoApproved", "Auto Approved"),
        ("manuallyApproved", "Manually Approved"),
        ("pendingReview", "Pending Review"),
        ("denied", "Denied"),
        ("fraudFlagged", "Fraud Flagged"),
        ("paymentPending", "Payment Pending")
    };

    private sealed record TimeBucket(string Key, string Label, DateTime Start, DateTime EndExclusive);

    private sealed class PlatformEmployeeProjection
    {
        public Guid EmployerId { get; init; }
        public Guid InvitationId { get; init; }
        public Guid? EmployeeId { get; init; }
        public string EmployeeName { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        public string CompanyName { get; init; } = string.Empty;
        public string Department { get; init; } = string.Empty;
        public string EmploymentType { get; init; } = string.Empty;
        public string InvitationStatus { get; init; } = string.Empty;
        public string AccountStatus { get; init; } = string.Empty;
        public DateTime DateInvited { get; init; }
        public DateTime? DateAcceptedOrExpired { get; init; }
        public int ClaimsCount { get; init; }
        public bool CanResend { get; init; }
    }

    private sealed class CompanySnapshot
    {
        public Guid CompanyId { get; init; }
        public string CompanyName { get; init; } = string.Empty;
        public string Ein { get; init; } = string.Empty;
        public string Status { get; init; } = string.Empty;
        public string PlanType { get; init; } = string.Empty;
        public int TotalEmployees { get; init; }
        public int ActiveEmployees { get; init; }
        public int PendingEmployees { get; init; }
        public int TotalClaims { get; init; }
        public int ApprovedClaims { get; init; }
        public int PendingClaims { get; init; }
        public int DeniedClaims { get; init; }
        public decimal TotalReimbursed { get; init; }
        public decimal ThisMonthReimbursed { get; init; }
        public decimal PoolBalance { get; init; }
        public decimal PoolAvailableRatio { get; init; }
        public int FraudFlags { get; init; }
        public DateTime JoinedDate { get; init; }
        public int DaysSinceJoined { get; init; }

        public AdminCompanyListItemDto ToListItem()
        {
            return new AdminCompanyListItemDto
            {
                CompanyId = CompanyId,
                CompanyName = CompanyName,
                Ein = Ein,
                Status = Status,
                PlanType = PlanType,
                TotalEmployees = TotalEmployees,
                ActiveEmployees = ActiveEmployees,
                PendingEmployees = PendingEmployees,
                TotalClaims = TotalClaims,
                ApprovedClaims = ApprovedClaims,
                PendingClaims = PendingClaims,
                DeniedClaims = DeniedClaims,
                TotalReimbursed = TotalReimbursed,
                ThisMonthReimbursed = ThisMonthReimbursed,
                PoolBalance = PoolBalance,
                PoolAvailableRatio = PoolAvailableRatio,
                FraudFlags = FraudFlags,
                JoinedDate = JoinedDate,
                DaysSinceJoined = DaysSinceJoined
            };
        }
    }
}
