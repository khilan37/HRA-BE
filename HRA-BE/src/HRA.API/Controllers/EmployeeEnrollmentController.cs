using System.Security.Claims;
using HRA.Application.Common.Interfaces;
using HRA.Application.DTOs.Common;
using HRA.Application.DTOs.Insurance;
using HRA.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRA.API.Controllers;

[ApiController]
[Route("api/v1/employee/enrollment")]
[Authorize(Roles = "Employee")]
public class EmployeeEnrollmentController : ControllerBase
{
    private readonly IEmployeeEnrollmentService _enrollmentService;
    private readonly IBlobStorageService _blobStorageService;

    public EmployeeEnrollmentController(
        IEmployeeEnrollmentService enrollmentService,
        IBlobStorageService blobStorageService)
    {
        _enrollmentService = enrollmentService;
        _blobStorageService = blobStorageService;
    }

    [HttpGet]
    public async Task<IActionResult> GetCurrent(CancellationToken cancellationToken)
    {
        var result = await _enrollmentService.GetCurrentEnrollmentAsync(GetEmployeeId(), cancellationToken);
        return Ok(ApiResponse<EmployeeEnrollmentResponse>.Ok(result));
    }

    [HttpPost("select-plan")]
    public async Task<IActionResult> SelectPlan([FromBody] SelectEmployeePlanRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _enrollmentService.SelectPlanAsync(GetEmployeeId(), request, cancellationToken);
            return Ok(ApiResponse<EmployeeEnrollmentResponse>.Ok(result, "Coverage selection saved successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<EmployeeEnrollmentResponse>.Fail(ex.Message));
        }
    }

    [HttpPost("{enrollmentId:guid}/proof")]
    public async Task<IActionResult> UploadProof(Guid enrollmentId, IFormFile file, CancellationToken cancellationToken)
    {
        try
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(ApiResponse<EmployeeEnrollmentResponse>.Fail("No proof document provided."));
            }

            using var stream = file.OpenReadStream();
            var blobUrl = await _blobStorageService.UploadDocumentAsync(file.FileName, stream, file.ContentType, cancellationToken);
            var result = await _enrollmentService.UploadProofAsync(GetEmployeeId(), enrollmentId, file.FileName, blobUrl, cancellationToken);
            return Ok(ApiResponse<EmployeeEnrollmentResponse>.Ok(result, "Coverage proof uploaded successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<EmployeeEnrollmentResponse>.Fail(ex.Message));
        }
    }

    private Guid GetEmployeeId()
    {
        var employeeIdClaim = User.FindFirstValue("employeeId");
        if (string.IsNullOrWhiteSpace(employeeIdClaim) || !Guid.TryParse(employeeIdClaim, out var employeeId))
        {
            throw new UnauthorizedAccessException("Employee context not found.");
        }

        return employeeId;
    }
}
