namespace HRA.Application.DTOs.Profile;

public class UserProfileResponse
{
    public string UserId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public DateTime? CreatedAt { get; set; }
}

public class UpdateProfileRequest
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
}

public class RequestEmailChangeRequest
{
    public string NewEmail { get; set; } = string.Empty;
}

public class VerifyEmailChangeRequest
{
    public string OtpCode { get; set; } = string.Empty;
    public string NewEmail { get; set; } = string.Empty;
}
