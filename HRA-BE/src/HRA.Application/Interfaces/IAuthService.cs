using HRA.Application.DTOs.Auth;

namespace HRA.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> RegisterEmployerAsync(RegisterEmployerRequest request);
    Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request);
    Task<AuthResponse> VerifyEmailAsync(VerifyEmailRequest request);
    Task<AuthResponse> VerifyEmailByRouteAsync(string userId, string token);
    Task<InvitationValidationResponse> ValidateInvitationAsync(string token);
    Task<AuthResponse> AcceptInvitationAsync(string token, AcceptInvitationRequest request);
    Task RevokeTokenAsync(string userId);
}
