using HRA.Domain.Common;

namespace HRA.Domain.Entities;

/// <summary>
/// Immutable audit log for tracking all PHI access and data modifications.
/// Required by HIPAA §164.312(b).
/// </summary>
public class AuditLog : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty; // "Create", "Read", "Update", "Delete"
    public string EntityType { get; set; } = string.Empty; // "Claim", "Employee", etc.
    public string? EntityId { get; set; }
    public string? OldValues { get; set; } // JSON snapshot before change
    public string? NewValues { get; set; } // JSON snapshot after change
    public string IpAddress { get; set; } = string.Empty;
    public string UserAgent { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
