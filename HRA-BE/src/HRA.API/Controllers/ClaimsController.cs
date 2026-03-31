using HRA.Application.DTOs.Claims;
using HRA.Application.DTOs.Common;
using HRA.Application.Interfaces;
using HRA.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace HRA.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class ClaimsController : ControllerBase
{
    private readonly IClaimService _claimService;
    private readonly IBlobStorageService _blobService;

    public ClaimsController(IClaimService claimService, IBlobStorageService blobService)
    {
        _claimService = claimService;
        _blobService = blobService;
    }

    /// <summary>
    /// Submit a new claim (Employee).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Employee")]
    public async Task<IActionResult> SubmitClaim([FromBody] SubmitClaimRequest request)
    {
        try
        {
            var employeeId = GetEmployeeId();
            var result = await _claimService.SubmitClaimAsync(employeeId, request);
            return Ok(ApiResponse<ClaimResponse>.Ok(result, "Claim submitted successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<ClaimResponse>.Fail(ex.Message));
        }
    }

    /// <summary>
    /// Get a single claim by ID.
    /// </summary>
    [HttpGet("{claimId:guid}")]
    public async Task<IActionResult> GetClaim(Guid claimId)
    {
        try
        {
            var result = await _claimService.GetClaimAsync(claimId);
            return Ok(ApiResponse<ClaimResponse>.Ok(result));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ApiResponse<ClaimResponse>.Fail(ex.Message));
        }
    }

    /// <summary>
    /// Get all claims for the current employee.
    /// </summary>
    [HttpGet("my-claims")]
    [Authorize(Roles = "Employee")]
    public async Task<IActionResult> GetMyClaims([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var employeeId = GetEmployeeId();
        var result = await _claimService.GetEmployeeClaimsAsync(employeeId, page, pageSize);
        return Ok(ApiResponse<ClaimListResponse>.Ok(result));
    }

    /// <summary>
    /// Get all claims for the employer's employees (Employer Admin).
    /// </summary>
    [HttpGet("employer/me")]
    [Authorize(Roles = "EmployerAdmin,SystemAdmin")]
    public async Task<IActionResult> GetMyEmployerClaims([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? status = null)
    {
        var employerIdClaim = User.FindFirst("employerId")?.Value;
        if (string.IsNullOrEmpty(employerIdClaim) || !Guid.TryParse(employerIdClaim, out var employerId))
            return Unauthorized(ApiResponse<ClaimListResponse>.Fail("Employer admin context not found."));

        var result = await _claimService.GetEmployerClaimsAsync(employerId, page, pageSize, status);
        return Ok(ApiResponse<ClaimListResponse>.Ok(result));
    }

    /// <summary>
    /// Review (approve/deny) a claim (Employer Admin).
    /// </summary>
    [HttpPost("{claimId:guid}/review")]
    [Authorize(Roles = "EmployerAdmin,SystemAdmin")]
    public async Task<IActionResult> ReviewClaim(Guid claimId, [FromBody] ReviewClaimRequest request)
    {
        try
        {
            var reviewerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "system";
            var result = await _claimService.ReviewClaimAsync(claimId, request, reviewerId);
            return Ok(ApiResponse<ClaimResponse>.Ok(result, "Claim reviewed successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<ClaimResponse>.Fail(ex.Message));
        }
    }

    /// <summary>
    /// Get employee dashboard data.
    /// </summary>
    [HttpGet("dashboard")]
    [Authorize(Roles = "Employee")]
    public async Task<IActionResult> GetDashboard()
    {
        try
        {
            var employeeId = GetEmployeeId();
            var result = await _claimService.GetEmployeeDashboardAsync(employeeId);
            return Ok(ApiResponse<EmployeeDashboardResponse>.Ok(result));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<EmployeeDashboardResponse>.Fail(ex.Message));
        }
    }

    /// <summary>
    /// Upload a secure receipt document to an existing claim (Employee).
    /// </summary>
    [HttpPost("{claimId:guid}/docs")]
    [Authorize(Roles = "Employee")]
    public async Task<IActionResult> UploadDocument(Guid claimId, IFormFile file)
    {
        try
        {
            if (file == null || file.Length == 0)
                return BadRequest(ApiResponse<string>.Fail("No file provided."));

            var employeeId = GetEmployeeId();
            
            // Stream the file bytes directly into the Azure Blob pipeline natively
            using var stream = file.OpenReadStream();
            var definitiveBlobUrl = await _blobService.UploadDocumentAsync(file.FileName, stream, file.ContentType);

            // Pass the generated SAS URL down into the database layer to map the document pointer
            await _claimService.UploadReceiptAsync(claimId, file.FileName, definitiveBlobUrl);

            return Ok(ApiResponse<string>.Ok(definitiveBlobUrl, "Receipt securely uploaded and attached to claim."));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<string>.Fail($"Storage error: {ex.Message}"));
        }
    }

    private Guid GetEmployeeId()
    {
        var employeeIdClaim = User.FindFirst("employeeId")?.Value;
        if (string.IsNullOrEmpty(employeeIdClaim) || !Guid.TryParse(employeeIdClaim, out var employeeId))
            throw new UnauthorizedAccessException("Employee ID not found in token.");
        return employeeId;
    }
}
