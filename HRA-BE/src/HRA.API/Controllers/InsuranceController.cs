using HRA.Application.DTOs.Common;
using HRA.Application.DTOs.Insurance;
using HRA.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRA.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class InsuranceController : ControllerBase
{
    private readonly ICmsMarketplaceService _cmsService;
    private readonly IStateConfigService _stateConfigService;

    public InsuranceController(ICmsMarketplaceService cmsService, IStateConfigService stateConfigService)
    {
        _cmsService = cmsService;
        _stateConfigService = stateConfigService;
    }

    /// <summary>
    /// Autocomplete healthcare providers across the US using CMS NPI Registry
    /// </summary>
    [HttpGet("providers/search")]
    [Authorize(Roles = "Employee")]
    public async Task<IActionResult> SearchProviders([FromQuery] CmsProviderSearchRequest request, CancellationToken ct)
    {
        var response = await _cmsService.AutocompleteProvidersAsync(request, ct);
        return Ok(ApiResponse<List<CmsProviderSearchResponse>>.Ok(response));
    }

    /// <summary>
    /// Search official ACA marketplace plans via CMS Hub
    /// </summary>
    [HttpPost("plans/search")]
    [Authorize(Roles = "Employee")]
    public async Task<IActionResult> SearchPlans([FromBody] CmsPlanSearchRequest request, CancellationToken ct)
    {
        var response = await _cmsService.SearchPlansAsync(request, ct);
        return Ok(ApiResponse<List<CmsPlanResponse>>.Ok(response));
    }

    /// <summary>
    /// Get active state-specific EOB disclosures.
    /// </summary>
    [HttpGet("state-config/{stateCode}")]
    public async Task<IActionResult> GetStateConfig(string stateCode, CancellationToken ct)
    {
        var response = await _stateConfigService.GetActiveAsync(stateCode, ct);
        return Ok(ApiResponse<StateConfigDto>.Ok(response));
    }

}
