using HRA.Application.DTOs.Auth;
using HRA.Application.DTOs.Common;
using HRA.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace HRA.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register/employer")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), 400)]
    public async Task<IActionResult> RegisterEmployer([FromBody] RegisterEmployerRequest request)
    {
        try
        {
            var result = await _authService.RegisterEmployerAsync(request);
            return Ok(ApiResponse<AuthResponse>.Ok(result, "Employer registration successful. Please verify your email."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<AuthResponse>.Fail(ex.Message));
        }
    }

    /// <summary>
    /// Register a new user (Employee, EmployerAdmin, ClinicAdmin).
    /// </summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), 400)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        try
        {
            var result = await _authService.RegisterAsync(request);
            return Ok(ApiResponse<AuthResponse>.Ok(result, "Registration successful."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<AuthResponse>.Fail(ex.Message));
        }
    }

    /// <summary>
    /// Login with email and password.
    /// </summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), 401)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        try
        {
            var result = await _authService.LoginAsync(request);
            return Ok(ApiResponse<AuthResponse>.Ok(result, "Login successful."));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(ApiResponse<AuthResponse>.Fail(ex.Message));
        }
    }

    /// <summary>
    /// Refresh an expired JWT token.
    /// </summary>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), 401)]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
    {
        try
        {
            var result = await _authService.RefreshTokenAsync(request);
            return Ok(ApiResponse<AuthResponse>.Ok(result));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(ApiResponse<AuthResponse>.Fail(ex.Message));
        }
    }

    /// <summary>
    /// Consume the cryptographically signed email token to un-restrict the Identity account.
    /// </summary>
    [HttpPost("verify-email")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), 400)]
    public async Task<IActionResult> VerifyEmail([FromBody] VerifyEmailRequest request)
    {
        try
        {
            var result = await _authService.VerifyEmailAsync(request);
            return Ok(ApiResponse<AuthResponse>.Ok(result, "Email successfully verified. Auto-login authenticated."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<AuthResponse>.Fail(ex.Message));
        }
    }

    [HttpGet("verify-email/{userId}/{token}")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), 400)]
    public async Task<IActionResult> VerifyEmailByRoute(string userId, string token)
    {
        try
        {
            var result = await _authService.VerifyEmailByRouteAsync(userId, token);
            return Ok(ApiResponse<AuthResponse>.Ok(result, "Email successfully verified. Auto-login authenticated."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<AuthResponse>.Fail(ex.Message));
        }
    }

    [HttpGet("invite/validate/{token}")]
    [ProducesResponseType(typeof(ApiResponse<InvitationValidationResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse<InvitationValidationResponse>), 400)]
    public async Task<IActionResult> ValidateInvitation(string token)
    {
        try
        {
            var result = await _authService.ValidateInvitationAsync(token);
            return Ok(ApiResponse<InvitationValidationResponse>.Ok(result));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<InvitationValidationResponse>.Fail(ex.Message));
        }
    }

    [HttpPost("invite/accept/{token}")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), 400)]
    public async Task<IActionResult> AcceptInvitation(string token, [FromBody] AcceptInvitationRequest request)
    {
        try
        {
            var result = await _authService.AcceptInvitationAsync(token, request);
            return Ok(ApiResponse<AuthResponse>.Ok(result, "Invitation accepted. Welcome to your HRA platform."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<AuthResponse>.Fail(ex.Message));
        }
    }
}
