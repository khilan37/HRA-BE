using HRA.Domain.Common;

namespace HRA.Domain.Entities;

/// <summary>
/// In-app notification for users.
/// </summary>
public class Notification : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? ActionUrl { get; set; }
    public string NotificationType { get; set; } = string.Empty; // "ClaimUpdate", "PaymentReceived", "PlanChange"
    public bool IsRead { get; set; } = false;
    public DateTime? ReadAt { get; set; }
}
