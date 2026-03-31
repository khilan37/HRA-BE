using HRA.Domain.Common;

namespace HRA.Domain.Entities;

/// <summary>
/// Immutable ledger recording step-by-step lifecycle actions across every Healthcare Claim.
/// </summary>
public class ClaimActivityLog : BaseEntity
{
    public Guid ClaimId { get; set; }
    public Claim Claim { get; set; } = null!;

    public string Action { get; set; } = string.Empty; // e.g., "Submitted", "Auto-Approved", "Denied", "Payment Initiated"
    
    public string PerformedBy { get; set; } = string.Empty; // e.g., "System (OCR)", or the User ID of the Employer Admin
    
    public DateTime PerformedAt { get; set; } = DateTime.UtcNow;

    public string? Notes { get; set; }
}
