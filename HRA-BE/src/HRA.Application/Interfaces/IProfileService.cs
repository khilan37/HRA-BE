using HRA.Application.DTOs.Profile;

namespace HRA.Application.Interfaces;

public interface IProfileService
{
    Task<UserProfileResponse> GetProfileAsync(string userId, string role);
    Task<UserProfileResponse> UpdateProfileAsync(string userId, string role, UpdateProfileRequest request);
    Task RequestEmailChangeAsync(string userId, string newEmail);
    Task VerifyEmailChangeAsync(string userId, VerifyEmailChangeRequest request);
}
