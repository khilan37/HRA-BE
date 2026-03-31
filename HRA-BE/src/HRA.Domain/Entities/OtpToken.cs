using HRA.Domain.Common;

namespace HRA.Domain.Entities;

public class OtpToken : BaseEntity
{
    public string UserId { get; set; } = string.Empty; // Binds to Identity ApplicationUser
    public string Purpose { get; set; } = "EmailChange"; // Identifies the cryptosystem workflow
    public string TokenHash { get; set; } = string.Empty; // Bcrypt hashed, 6-digit PIN never stored in plaintext
    public string? NewEmail { get; set; } // Temporary buffer for email transition workflow
    public DateTime ExpiresAt { get; set; }
    public bool IsUsed { get; set; } = false;
}
