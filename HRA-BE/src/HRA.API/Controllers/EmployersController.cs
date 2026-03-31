using HRA.Application.DTOs.Common;
using HRA.Application.DTOs.Employer;
using HRA.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRA.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class EmployersController : ControllerBase
{
    private readonly IEmployerService _employerService;

    public EmployersController(IEmployerService employerService)
    {
        _employerService = employerService;
    }

    /// <summary>
    /// Register a new employer/company.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "SystemAdmin")]
    public async Task<IActionResult> CreateEmployer([FromBody] CreateEmployerRequest request)
    {
        try
        {
            var result = await _employerService.CreateEmployerAsync(request);
            return Ok(ApiResponse<EmployerResponse>.Ok(result, "Employer created successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<EmployerResponse>.Fail(ex.Message));
        }
    }

    /// <summary>
    /// Get employer details.
    /// </summary>
    [HttpGet("{employerId:guid}")]
    [Authorize(Roles = "EmployerAdmin,SystemAdmin")]
    public async Task<IActionResult> GetEmployer(Guid employerId)
    {
        try
        {
            var result = await _employerService.GetEmployerAsync(employerId);
            return Ok(ApiResponse<EmployerResponse>.Ok(result));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ApiResponse<EmployerResponse>.Fail(ex.Message));
        }
    }

    /// <summary>
    /// Update employer details.
    /// </summary>
    [HttpPut("{employerId:guid}")]
    [Authorize(Roles = "EmployerAdmin,SystemAdmin")]
    public async Task<IActionResult> UpdateEmployer(Guid employerId, [FromBody] CreateEmployerRequest request)
    {
        try
        {
            var result = await _employerService.UpdateEmployerAsync(employerId, request);
            return Ok(ApiResponse<EmployerResponse>.Ok(result, "Employer updated."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<EmployerResponse>.Fail(ex.Message));
        }
    }

    /// <summary>
    /// Create an HRA plan for an employer.
    /// </summary>
    [HttpPost("{employerId:guid}/plans")]
    [Authorize(Roles = "EmployerAdmin,SystemAdmin")]
    public async Task<IActionResult> CreatePlan(Guid employerId, [FromBody] CreateHraPlanRequest request)
    {
        try
        {
            var result = await _employerService.CreateHraPlanAsync(employerId, request);
            return Ok(ApiResponse<HraPlanResponse>.Ok(result, "Plan created successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<HraPlanResponse>.Fail(ex.Message));
        }
    }

    /// <summary>
    /// Get all plans for an employer.
    /// </summary>
    [HttpGet("{employerId:guid}/plans")]
    [Authorize(Roles = "EmployerAdmin,SystemAdmin,Employee")]
    public async Task<IActionResult> GetPlans(Guid employerId)
    {
        var result = await _employerService.GetEmployerPlansAsync(employerId);
        return Ok(ApiResponse<List<HraPlanResponse>>.Ok(result));
    }

    /// <summary>
    /// Update an HRA plan.
    /// </summary>
    [HttpPut("plans/{planId:guid}")]
    [Authorize(Roles = "EmployerAdmin,SystemAdmin")]
    public async Task<IActionResult> UpdatePlan(Guid planId, [FromBody] CreateHraPlanRequest request)
    {
        try
        {
            var result = await _employerService.UpdatePlanAsync(planId, request);
            return Ok(ApiResponse<HraPlanResponse>.Ok(result, "Plan updated."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<HraPlanResponse>.Fail(ex.Message));
        }
    }

    /// <summary>
    /// Deactivate an HRA plan.
    /// </summary>
    [HttpDelete("plans/{planId:guid}")]
    [Authorize(Roles = "EmployerAdmin,SystemAdmin")]
    public async Task<IActionResult> DeactivatePlan(Guid planId)
    {
        try
        {
            await _employerService.DeactivatePlanAsync(planId);
            return Ok(ApiResponse<string>.Ok("Plan deactivated.", "Plan deactivated successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<string>.Fail(ex.Message));
        }
    }
}
