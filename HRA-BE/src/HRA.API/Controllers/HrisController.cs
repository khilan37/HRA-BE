using HRA.Application.DTOs.Common;
using HRA.Application.DTOs.Hris;
using HRA.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRA.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize(Roles = "EmployerAdmin,SystemAdmin")]
public class HrisController : ControllerBase
{
    private readonly IHrisIntegrationService _hrisIntegrationService;

    public HrisController(IHrisIntegrationService hrisIntegrationService)
    {
        _hrisIntegrationService = hrisIntegrationService;
    }

    [HttpPost("sync")]
    public async Task<IActionResult> Sync([FromBody] HrisSyncRequest request, CancellationToken ct)
    {
        var result = await _hrisIntegrationService.SyncEmployerRosterAsync(request, ct);
        return Ok(ApiResponse<HrisSyncResult>.Ok(result, "HRIS roster sync triggered (stub)."));
    }

    [HttpPost("webhook/{provider}")]
    [AllowAnonymous]
    public async Task<IActionResult> Webhook(string provider, [FromBody] object payload, [FromHeader(Name = "X-Signature")] string signature, CancellationToken ct)
    {
        await _hrisIntegrationService.HandleWebhookAsync(provider, payload?.ToString() ?? string.Empty, signature, ct);
        return Ok(ApiResponse<string>.Ok("ok"));
    }

    [HttpGet("roster/{employerId}")]
    public async Task<IActionResult> GetRoster(Guid employerId, CancellationToken ct)
    {
        var request = new HrisRosterRequest(employerId);
        var result = await _hrisIntegrationService.GetEmployeeRosterAsync(request, ct);
        return Ok(ApiResponse<HrisRosterResponse>.Ok(result, "Roster retrieved"));
    }
}
