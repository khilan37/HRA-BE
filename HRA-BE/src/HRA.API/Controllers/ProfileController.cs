using HRA.Application.DTOs.Common;
using HRA.Application.DTOs.Profile;
using HRA.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace HRA.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize] // All Profile endpoints require an active JWT session
public class ProfileController : ControllerBase
{
    private readonly IProfileService _profileService;

    public ProfileController(IProfileService profileService)
    {
        _profileService = profileService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<UserProfileResponse>), 200)]
    public async Task<IActionResult> GetProfile()
    {
        try
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var role = User.FindFirstValue(ClaimTypes.Role)!;
            
            var profile = await _profileService.GetProfileAsync(userId, role);
            return Ok(ApiResponse<UserProfileResponse>.Ok(profile));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<UserProfileResponse>.Fail(ex.Message));
        }
    }

    [HttpPut]
    [ProducesResponseType(typeof(ApiResponse<UserProfileResponse>), 200)]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        try
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var role = User.FindFirstValue(ClaimTypes.Role)!;
            
            var profile = await _profileService.UpdateProfileAsync(userId, role, request);
            return Ok(ApiResponse<UserProfileResponse>.Ok(profile, "Profile updated successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<UserProfileResponse>.Fail(ex.Message));
        }
    }

    [HttpPost("email/request-change")]
    [ProducesResponseType(typeof(ApiResponse<string>), 200)]
    public async Task<IActionResult> RequestEmailChange([FromBody] RequestEmailChangeRequest request)
    {
        try
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            await _profileService.RequestEmailChangeAsync(userId, request.NewEmail);
            return Ok(ApiResponse<string>.Ok(null, "Secure OTP sent successfully to the original email address."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<string>.Fail(ex.Message));
        }
    }

    [HttpPost("email/verify-change")]
    [ProducesResponseType(typeof(ApiResponse<string>), 200)]
    public async Task<IActionResult> VerifyEmailChange([FromBody] VerifyEmailChangeRequest request)
    {
        try
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            await _profileService.VerifyEmailChangeAsync(userId, request);
            return Ok(ApiResponse<string>.Ok(null, "Email transition validated and permanently applied."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<string>.Fail(ex.Message));
        }
    }
}
