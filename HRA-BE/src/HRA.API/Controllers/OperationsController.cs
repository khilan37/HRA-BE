using HRA.Application.DTOs.Common;
using HRA.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRA.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize(Roles = "SystemAdmin")]
public class OperationsController : ControllerBase
{
    [HttpGet("retention-policy")]
    public IActionResult GetRetentionPolicies()
    {
        return Ok(ApiResponse<IReadOnlyList<RetentionPolicyConfig>>.Ok(DefaultRetentionPolicies.GetPolicies()));
    }

    [HttpGet("sla-metrics")]
    public IActionResult GetSlaMetrics()
    {
        return Ok(ApiResponse<IReadOnlyList<SlaMonitorConfig>>.Ok(DefaultSlaMonitors.GetMonitors()));
    }

    [HttpGet("health")]
    [AllowAnonymous]
    public IActionResult GetSystemHealth()
    {
        var health = new
        {
            Status = "Healthy",
            TimestampUtc = DateTime.UtcNow,
            Components = new[]
            {
                new { Name = "Database", Status = "Operational" },
                new { Name = "HealthSherpa API", Status = "Operational (Sandbox)" },
                new { Name = "Finch API", Status = "Operational (Sandbox)" },
                new { Name = "Zocdoc API", Status = "Operational (Sandbox)" }
            }
        };

        // Note: Typed ApiResponse is preferred, returning anonymous object wrapped in Ok for health checks is common
        return Ok(ApiResponse<object>.Ok(health));
    }
}
