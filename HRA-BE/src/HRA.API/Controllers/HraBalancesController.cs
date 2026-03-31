using HRA.Application.DTOs.Common;
using HRA.Application.DTOs.HraBalances;
using HRA.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRA.API.Controllers;

[ApiController]
[Route("api/v1/hra/balance")]
[Authorize]
public class HraBalancesController : ControllerBase
{
    private readonly IHraBalanceService _balanceService;

    public HraBalancesController(IHraBalanceService balanceService)
    {
        _balanceService = balanceService;
    }

    /// <summary>
    /// Generates the real-time financial limitations and usage allocations for the Employee Dashboard widget.
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "Employee")]
    public async Task<IActionResult> GetMyBalance([FromQuery] int? planYear = null)
    {
        try
        {
            var employeeIdClaim = User.FindFirst("employeeId")?.Value;
            if (string.IsNullOrEmpty(employeeIdClaim) || !Guid.TryParse(employeeIdClaim, out var employeeId))
                return Unauthorized(ApiResponse<string>.Fail("Employee ID strictly required across Balance requests."));

            var result = await _balanceService.GetBalanceAsync(employeeId, planYear);
            return Ok(ApiResponse<HraBalanceResponse>.Ok(result, "Dashboard balance retrieved successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<string>.Fail(ex.Message));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<string>.Fail($"Internal calculation error: {ex.Message}"));
        }
    }
}
