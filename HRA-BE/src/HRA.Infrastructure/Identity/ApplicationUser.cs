using Microsoft.AspNetCore.Identity;

namespace HRA.Infrastructure.Identity;

/// <summary>
/// Extended ASP.NET Identity user with HRA-specific fields.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty; // Maps to UserRole enum
    public Guid? EmployerId { get; set; }
    public Guid? EmployeeId { get; set; }
    public Guid? InvitationId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiryTime { get; set; }
}
