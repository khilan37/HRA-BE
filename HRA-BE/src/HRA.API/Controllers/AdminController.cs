using System.Text;
using HRA.Application.DTOs.Admin;
using HRA.Application.DTOs.Common;
using HRA.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRA.API.Controllers;

[ApiController]
[Route("api/v1/admin")]
[Authorize(Roles = "SystemAdmin")]
public class AdminController : ControllerBase
{
    private readonly IAdminDashboardService _adminDashboardService;

    public AdminController(IAdminDashboardService adminDashboardService)
    {
        _adminDashboardService = adminDashboardService;
    }

    [HttpGet("dashboard/summary")]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        var result = await _adminDashboardService.GetSummaryAsync(cancellationToken);
        return Ok(ApiResponse<AdminDashboardSummaryResponse>.Ok(result));
    }

    [HttpGet("dashboard/growth")]
    public async Task<IActionResult> GetGrowth([FromQuery] string period = "month", [FromQuery] DateTime? startDate = null, [FromQuery] DateTime? endDate = null, CancellationToken cancellationToken = default)
    {
        var result = await _adminDashboardService.GetGrowthAsync(period, startDate, endDate, cancellationToken);
        return Ok(ApiResponse<AdminGrowthResponse>.Ok(result));
    }

    [HttpGet("dashboard/claims-breakdown")]
    public async Task<IActionResult> GetClaimsBreakdown([FromQuery] string period = "month", CancellationToken cancellationToken = default)
    {
        var result = await _adminDashboardService.GetClaimsBreakdownAsync(period, cancellationToken);
        return Ok(ApiResponse<AdminClaimsBreakdownResponse>.Ok(result));
    }

    [HttpGet("dashboard/reimbursements-trend")]
    public async Task<IActionResult> GetReimbursementsTrend(CancellationToken cancellationToken)
    {
        var result = await _adminDashboardService.GetReimbursementsTrendAsync(cancellationToken);
        return Ok(ApiResponse<AdminReimbursementsTrendResponse>.Ok(result));
    }

    [HttpGet("dashboard/top-companies")]
    public async Task<IActionResult> GetTopCompanies([FromQuery] string sortBy = "claims", CancellationToken cancellationToken = default)
    {
        var result = await _adminDashboardService.GetTopCompaniesAsync(sortBy, cancellationToken);
        return Ok(ApiResponse<AdminTopCompaniesResponse>.Ok(result));
    }

    [HttpGet("companies")]
    public async Task<IActionResult> GetCompanies(
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        [FromQuery] string? planType = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await _adminDashboardService.GetCompaniesAsync(search, status, planType, sortBy, page, pageSize, cancellationToken);
        return Ok(ApiResponse<AdminCompanyListResponse>.Ok(result));
    }

    [HttpGet("companies/{id:guid}")]
    public async Task<IActionResult> GetCompany(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _adminDashboardService.GetCompanyDetailAsync(id, cancellationToken);
            return Ok(ApiResponse<AdminCompanyDetailResponse>.Ok(result));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ApiResponse<AdminCompanyDetailResponse>.Fail(ex.Message));
        }
    }

    [HttpGet("companies/{id:guid}/employees")]
    public async Task<IActionResult> GetCompanyEmployees(Guid id, [FromQuery] string? search = null, CancellationToken cancellationToken = default)
    {
        var result = await _adminDashboardService.GetCompanyEmployeesAsync(id, search, cancellationToken);
        return Ok(ApiResponse<AdminCompanyEmployeeListResponse>.Ok(result));
    }

    [HttpGet("companies/{id:guid}/claims")]
    public async Task<IActionResult> GetCompanyClaims(Guid id, [FromQuery] string? status = null, [FromQuery] string? sortBy = null, CancellationToken cancellationToken = default)
    {
        var result = await _adminDashboardService.GetCompanyClaimsAsync(id, status, sortBy, cancellationToken);
        return Ok(ApiResponse<AdminCompanyClaimListResponse>.Ok(result));
    }

    [HttpGet("companies/{id:guid}/payments")]
    public async Task<IActionResult> GetCompanyPayments(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await _adminDashboardService.GetCompanyPaymentsAsync(id, cancellationToken);
        return Ok(ApiResponse<AdminCompanyPaymentListResponse>.Ok(result));
    }

    [HttpGet("companies/{id:guid}/analytics")]
    public async Task<IActionResult> GetCompanyAnalytics(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await _adminDashboardService.GetCompanyAnalyticsAsync(id, cancellationToken);
        return Ok(ApiResponse<AdminCompanyAnalyticsResponse>.Ok(result));
    }

    [HttpGet("employees")]
    public async Task<IActionResult> GetEmployees(
        [FromQuery] string? search = null,
        [FromQuery] Guid? company = null,
        [FromQuery] string? status = null,
        [FromQuery] string? employment = null,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await _adminDashboardService.GetEmployeesAsync(search, company, status, employment, startDate, endDate, page, pageSize, cancellationToken);
        return Ok(ApiResponse<AdminPlatformEmployeeListResponse>.Ok(result));
    }

    [HttpPut("companies/{id:guid}/suspend")]
    public async Task<IActionResult> SuspendCompany(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _adminDashboardService.SuspendCompanyAsync(id, cancellationToken);
            return Ok(ApiResponse<string>.Ok("Company suspended.", "Company suspended successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ApiResponse<string>.Fail(ex.Message));
        }
    }

    [HttpPut("companies/{id:guid}/activate")]
    public async Task<IActionResult> ActivateCompany(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _adminDashboardService.ActivateCompanyAsync(id, cancellationToken);
            return Ok(ApiResponse<string>.Ok("Company activated.", "Company activated successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ApiResponse<string>.Fail(ex.Message));
        }
    }

    [HttpGet("export/companies")]
    public async Task<IActionResult> ExportCompanies(
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        [FromQuery] string? planType = null,
        [FromQuery] string? sortBy = null,
        CancellationToken cancellationToken = default)
    {
        var csv = await _adminDashboardService.ExportCompaniesCsvAsync(search, status, planType, sortBy, cancellationToken);
        return File(Encoding.UTF8.GetBytes(csv), "text/csv", $"admin-companies-{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
    }

    [HttpGet("export/employees")]
    public async Task<IActionResult> ExportEmployees(
        [FromQuery] string? search = null,
        [FromQuery] Guid? company = null,
        [FromQuery] string? status = null,
        [FromQuery] string? employment = null,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        CancellationToken cancellationToken = default)
    {
        var csv = await _adminDashboardService.ExportEmployeesCsvAsync(search, company, status, employment, startDate, endDate, cancellationToken);
        return File(Encoding.UTF8.GetBytes(csv), "text/csv", $"admin-employees-{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
    }
}
