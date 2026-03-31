using HRA.Domain.Common;

namespace HRA.Domain.Entities;

/// <summary>
/// Relational array mapping physical blob storage files to specific Healthcare Claims.
/// </summary>
public class ClaimDocument : BaseEntity
{
    public Guid ClaimId { get; set; }
    public Claim Claim { get; set; } = null!;

    // Resolves securely via SAS Tokens from Azure Blob Storage
    public string DocumentUrl { get; set; } = string.Empty;
    
    // e.g., "Receipt", "Explanation of Benefits", "Employer Additional Request"
    public string DocumentType { get; set; } = string.Empty;

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    public string UploadedBy { get; set; } = string.Empty; // User ID
}
