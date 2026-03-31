namespace HRA.Application.DTOs.Admin;

public class AdminMetricDto
{
    public string Label { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public decimal ChangePercent { get; set; }
    public bool TrendUp { get; set; }
    public string AccentKey { get; set; } = string.Empty;
    public string IconKey { get; set; } = string.Empty;
}

public class AdminDashboardSummaryResponse
{
    public DateTime LastUpdated { get; set; }
    public AdminMetricDto TotalCompanies { get; set; } = new();
    public AdminMetricDto ActiveCompanies { get; set; } = new();
    public AdminMetricDto TotalEmployees { get; set; } = new();
    public AdminMetricDto TotalClaims { get; set; } = new();
    public AdminMetricDto TotalReimbursed { get; set; } = new();
    public AdminMetricDto FraudFlags { get; set; } = new();
}

public class AdminGrowthPointDto
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public int Companies { get; set; }
    public int Employees { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
}

public class AdminGrowthResponse
{
    public string Period { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public IReadOnlyList<AdminGrowthPointDto> Points { get; set; } = Array.Empty<AdminGrowthPointDto>();
}

public class AdminClaimsBreakdownItemDto
{
    public string StatusKey { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal Percentage { get; set; }
}

public class AdminClaimsBreakdownResponse
{
    public string Period { get; set; } = string.Empty;
    public int TotalClaims { get; set; }
    public IReadOnlyList<AdminClaimsBreakdownItemDto> Items { get; set; } = Array.Empty<AdminClaimsBreakdownItemDto>();
}

public class AdminReimbursementTrendPointDto
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int PaymentCount { get; set; }
}

public class AdminReimbursementsTrendResponse
{
    public IReadOnlyList<AdminReimbursementTrendPointDto> Points { get; set; } = Array.Empty<AdminReimbursementTrendPointDto>();
}

public class AdminTopCompanyDto
{
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public int ClaimCount { get; set; }
    public decimal TotalReimbursed { get; set; }
    public int EmployeeCount { get; set; }
    public int FraudFlags { get; set; }
    public decimal MetricValue { get; set; }
}

public class AdminTopCompaniesResponse
{
    public string SortBy { get; set; } = string.Empty;
    public IReadOnlyList<AdminTopCompanyDto> Items { get; set; } = Array.Empty<AdminTopCompanyDto>();
}

public class AdminCompanyListItemDto
{
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string Ein { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string PlanType { get; set; } = string.Empty;
    public int TotalEmployees { get; set; }
    public int ActiveEmployees { get; set; }
    public int PendingEmployees { get; set; }
    public int TotalClaims { get; set; }
    public int ApprovedClaims { get; set; }
    public int PendingClaims { get; set; }
    public int DeniedClaims { get; set; }
    public decimal TotalReimbursed { get; set; }
    public decimal ThisMonthReimbursed { get; set; }
    public decimal PoolBalance { get; set; }
    public decimal PoolAvailableRatio { get; set; }
    public int FraudFlags { get; set; }
    public DateTime JoinedDate { get; set; }
    public int DaysSinceJoined { get; set; }
}

public class AdminCompanyListResponse
{
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public IReadOnlyList<AdminCompanyListItemDto> Companies { get; set; } = Array.Empty<AdminCompanyListItemDto>();
}

public class AdminCompanyOverviewDto
{
    public int TotalEmployees { get; set; }
    public int TotalClaims { get; set; }
    public decimal TotalReimbursed { get; set; }
    public decimal PoolBalance { get; set; }
}

public class AdminCompanyPlanDto
{
    public string PlanName { get; set; } = string.Empty;
    public string PlanType { get; set; } = string.Empty;
    public decimal MonthlyContributionSingle { get; set; }
    public decimal MonthlyContributionFamily { get; set; }
    public decimal AnnualCapSingle { get; set; }
    public decimal AnnualCapFamily { get; set; }
    public DateTime? PlanStartDate { get; set; }
    public DateTime? PlanEndDate { get; set; }
    public bool IsActive { get; set; }
}

public class AdminCompanyActivityDto
{
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}

public class AdminCompanyDetailResponse
{
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string Ein { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string PlanType { get; set; } = string.Empty;
    public DateTime JoinedDate { get; set; }
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string ZipCode { get; set; } = string.Empty;
    public string AdminName { get; set; } = string.Empty;
    public string AdminEmail { get; set; } = string.Empty;
    public AdminCompanyOverviewDto Overview { get; set; } = new();
    public AdminCompanyPlanDto Plan { get; set; } = new();
    public IReadOnlyList<AdminCompanyActivityDto> RecentActivities { get; set; } = Array.Empty<AdminCompanyActivityDto>();
}

public class AdminCompanyEmployeeRowDto
{
    public Guid? EmployeeId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string EmailMasked { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int ClaimsCount { get; set; }
    public decimal HraUsed { get; set; }
    public DateTime? JoinedDate { get; set; }
    public string Department { get; set; } = string.Empty;
    public string EmploymentType { get; set; } = string.Empty;
}

public class AdminCompanyEmployeeListResponse
{
    public Guid CompanyId { get; set; }
    public int TotalCount { get; set; }
    public IReadOnlyList<AdminCompanyEmployeeRowDto> Employees { get; set; } = Array.Empty<AdminCompanyEmployeeRowDto>();
}

public class AdminCompanyClaimRowDto
{
    public Guid ClaimId { get; set; }
    public string ClaimNumber { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? DateSubmitted { get; set; }
    public DateTime? DateResolved { get; set; }
    public bool IsFraudFlagged { get; set; }
}

public class AdminCompanyClaimListResponse
{
    public Guid CompanyId { get; set; }
    public int TotalCount { get; set; }
    public IReadOnlyList<AdminCompanyClaimRowDto> Claims { get; set; } = Array.Empty<AdminCompanyClaimRowDto>();
}

public class AdminCompanyPaymentRowDto
{
    public DateTime? Date { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Status { get; set; } = string.Empty;
    public string StripeIdMasked { get; set; } = string.Empty;
}

public class AdminCompanyPaymentListResponse
{
    public Guid CompanyId { get; set; }
    public int TotalCount { get; set; }
    public IReadOnlyList<AdminCompanyPaymentRowDto> Payments { get; set; } = Array.Empty<AdminCompanyPaymentRowDto>();
}

public class AdminAnalyticsPointDto
{
    public string Label { get; set; } = string.Empty;
    public decimal Value { get; set; }
}

public class AdminAnalyticsBreakdownItemDto
{
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal Percentage { get; set; }
}

public class AdminEmployeeUtilizationDto
{
    public string EmployeeName { get; set; } = string.Empty;
    public decimal UsedAmount { get; set; }
    public decimal AnnualLimit { get; set; }
    public decimal UtilizationRate { get; set; }
}

public class AdminCompanyAnalyticsResponse
{
    public IReadOnlyList<AdminAnalyticsPointDto> ClaimsTrend { get; set; } = Array.Empty<AdminAnalyticsPointDto>();
    public IReadOnlyList<AdminAnalyticsBreakdownItemDto> CategoryBreakdown { get; set; } = Array.Empty<AdminAnalyticsBreakdownItemDto>();
    public IReadOnlyList<AdminEmployeeUtilizationDto> Utilization { get; set; } = Array.Empty<AdminEmployeeUtilizationDto>();
}

public class AdminCompanyFilterOptionDto
{
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
}

public class AdminPlatformEmployeeRowDto
{
    public Guid InvitationId { get; set; }
    public Guid? EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string EmailMasked { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string EmploymentType { get; set; } = string.Empty;
    public string InvitationStatus { get; set; } = string.Empty;
    public string AccountStatus { get; set; } = string.Empty;
    public DateTime DateInvited { get; set; }
    public DateTime? DateAcceptedOrExpired { get; set; }
    public int ClaimsCount { get; set; }
    public bool CanResend { get; set; }
}

public class AdminPlatformEmployeeListResponse
{
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public IReadOnlyList<AdminCompanyFilterOptionDto> Companies { get; set; } = Array.Empty<AdminCompanyFilterOptionDto>();
    public IReadOnlyList<AdminPlatformEmployeeRowDto> Employees { get; set; } = Array.Empty<AdminPlatformEmployeeRowDto>();
}
