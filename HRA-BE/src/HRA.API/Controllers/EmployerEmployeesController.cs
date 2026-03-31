using System.Security.Claims;
using HRA.Application.DTOs.Common;
using HRA.Application.DTOs.Employer;
using HRA.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRA.API.Controllers;

[ApiController]
[Route("api/v1/employer/employees")]
[Authorize(Roles = "EmployerAdmin")]
public class EmployerEmployeesController : ControllerBase
{
    private readonly IEmployerWorkforceService _workforceService;

    public EmployerEmployeesController(IEmployerWorkforceService workforceService)
    {
        _workforceService = workforceService;
    }

    [HttpPost("invite")]
    public async Task<IActionResult> InviteEmployee([FromBody] InviteEmployeeRequest request)
    {
        try
        {
            var invitationId = await _workforceService.InviteEmployeeAsync(GetEmployerId(), GetUserId(), request);
            return Ok(ApiResponse<Guid>.Ok(invitationId, "Invitation sent successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<Guid>.Fail(ex.Message));
        }
    }

    [HttpGet("invitations")]
    public async Task<IActionResult> GetInvitations()
    {
        var result = await _workforceService.GetInvitationsAsync(GetEmployerId());
        return Ok(ApiResponse<List<InvitationListItemResponse>>.Ok(result));
    }

    [HttpPost("invite/{id:guid}/resend")]
    public async Task<IActionResult> ResendInvitation(Guid id)
    {
        try
        {
            await _workforceService.ResendInvitationAsync(GetEmployerId(), id, GetUserId());
            return Ok(ApiResponse<string>.Ok("Invitation resent.", "Invitation resent successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<string>.Fail(ex.Message));
        }
    }

    [HttpDelete("invite/{id:guid}")]
    public async Task<IActionResult> CancelInvitation(Guid id)
    {
        try
        {
            await _workforceService.CancelInvitationAsync(GetEmployerId(), id, GetUserId());
            return Ok(ApiResponse<string>.Ok("Invitation cancelled.", "Invitation cancelled successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<string>.Fail(ex.Message));
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetEmployees(
        [FromQuery] string? search = null,
        [FromQuery] string? invitationStatus = null,
        [FromQuery] string? department = null,
        [FromQuery] string? employmentType = null)
    {
        var result = await _workforceService.GetEmployeesAsync(GetEmployerId(), search, invitationStatus, department, employmentType);
        return Ok(ApiResponse<EmployerEmployeeListResponse>.Ok(result));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetEmployee(Guid id)
    {
        try
        {
            var result = await _workforceService.GetEmployeeAsync(GetEmployerId(), id);
            return Ok(ApiResponse<EmployerEmployeeDetailResponse>.Ok(result));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ApiResponse<EmployerEmployeeDetailResponse>.Fail(ex.Message));
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateEmployee(Guid id, [FromBody] UpdateEmployerEmployeeRequest request)
    {
        try
        {
            var result = await _workforceService.UpdateEmployeeAsync(GetEmployerId(), id, request);
            return Ok(ApiResponse<EmployerEmployeeDetailResponse>.Ok(result, "Employee updated."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<EmployerEmployeeDetailResponse>.Fail(ex.Message));
        }
    }

    [HttpPut("{id:guid}/deactivate")]
    public async Task<IActionResult> DeactivateEmployee(Guid id)
    {
        try
        {
            await _workforceService.DeactivateEmployeeAsync(GetEmployerId(), id, GetUserId());
            return Ok(ApiResponse<string>.Ok("Employee deactivated.", "Employee deactivated successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<string>.Fail(ex.Message));
        }
    }

    [HttpPut("{id:guid}/reactivate")]
    public async Task<IActionResult> ReactivateEmployee(Guid id)
    {
        try
        {
            await _workforceService.ReactivateEmployeeAsync(GetEmployerId(), id, GetUserId());
            return Ok(ApiResponse<string>.Ok("Employee reactivated.", "Employee reactivated successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<string>.Fail(ex.Message));
        }
    }

    private Guid GetEmployerId()
    {
        var employerIdClaim = User.FindFirst("employerId")?.Value;
        if (string.IsNullOrWhiteSpace(employerIdClaim) || !Guid.TryParse(employerIdClaim, out var employerId))
        {
            throw new UnauthorizedAccessException("Employer context not found.");
        }

        return employerId;
    }

    private string GetUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException("User context not found.");
    }
}
