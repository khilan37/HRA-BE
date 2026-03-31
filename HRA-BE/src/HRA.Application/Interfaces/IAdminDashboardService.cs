using HRA.Application.DTOs.Admin;

namespace HRA.Application.Interfaces;

public interface IAdminDashboardService
{
    Task<AdminDashboardSummaryResponse> GetSummaryAsync(CancellationToken cancellationToken = default);
    Task<AdminGrowthResponse> GetGrowthAsync(string period, DateTime? startDate, DateTime? endDate, CancellationToken cancellationToken = default);
    Task<AdminClaimsBreakdownResponse> GetClaimsBreakdownAsync(string period, CancellationToken cancellationToken = default);
    Task<AdminReimbursementsTrendResponse> GetReimbursementsTrendAsync(CancellationToken cancellationToken = default);
    Task<AdminTopCompaniesResponse> GetTopCompaniesAsync(string sortBy, CancellationToken cancellationToken = default);
    Task<AdminCompanyListResponse> GetCompaniesAsync(string? search, string? status, string? planType, string? sortBy, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<AdminCompanyDetailResponse> GetCompanyDetailAsync(Guid companyId, CancellationToken cancellationToken = default);
    Task<AdminCompanyEmployeeListResponse> GetCompanyEmployeesAsync(Guid companyId, string? search, CancellationToken cancellationToken = default);
    Task<AdminCompanyClaimListResponse> GetCompanyClaimsAsync(Guid companyId, string? status, string? sortBy, CancellationToken cancellationToken = default);
    Task<AdminCompanyPaymentListResponse> GetCompanyPaymentsAsync(Guid companyId, CancellationToken cancellationToken = default);
    Task<AdminCompanyAnalyticsResponse> GetCompanyAnalyticsAsync(Guid companyId, CancellationToken cancellationToken = default);
    Task<AdminPlatformEmployeeListResponse> GetEmployeesAsync(string? search, Guid? companyId, string? status, string? employmentType, DateTime? startDate, DateTime? endDate, int page, int pageSize, CancellationToken cancellationToken = default);
    Task SuspendCompanyAsync(Guid companyId, CancellationToken cancellationToken = default);
    Task ActivateCompanyAsync(Guid companyId, CancellationToken cancellationToken = default);
    Task<string> ExportCompaniesCsvAsync(string? search, string? status, string? planType, string? sortBy, CancellationToken cancellationToken = default);
    Task<string> ExportEmployeesCsvAsync(string? search, Guid? companyId, string? status, string? employmentType, DateTime? startDate, DateTime? endDate, CancellationToken cancellationToken = default);
}
