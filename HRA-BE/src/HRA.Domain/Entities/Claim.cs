using HRA.Domain.Common;
using HRA.Domain.Enums;

namespace HRA.Domain.Entities;

/// <summary>
/// Represents a claim submitted by an employee or clinic for HRA reimbursement.
/// </summary>
public class Claim : BaseEntity
{
    // Claim identification
    public string ClaimNumber { get; set; } = string.Empty; // Auto-generated, e.g. CLM-2026-00001

    // Service details
    public DateTime ServiceDate { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public string ProviderNPI { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ExpenseCategory ExpenseCategory { get; set; }

    // Financial
    public decimal ClaimedAmount { get; set; }
    public decimal ApprovedAmount { get; set; } = 0;
    public decimal PaidAmount { get; set; } = 0;

    // Status
    public ClaimStatus Status { get; set; } = ClaimStatus.Draft;
    public string? DenialReason { get; set; }
    public string? ReviewNotes { get; set; }

    // Dates
    public DateTime? SubmittedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? ReviewedBy { get; set; }

    // Document attachments
    public string? ReceiptBlobUrl { get; set; }  // Azure Blob URL
    public string? ReceiptFileName { get; set; }

    // AI OCR results
    public string? OcrExtractedData { get; set; }  // JSON from Azure Form Recognizer
    public decimal? OcrConfidenceScore { get; set; }
    public bool IsOcrProcessed { get; set; } = false;

    // Fraud detection
    public decimal? FraudScore { get; set; }
    public string? FraudFlags { get; set; }  // JSON array of triggered fraud rules
    public bool IsFraudFlagged { get; set; } = false;

    // ICD-10 / CPT codes (for clinic-submitted claims)
    public string? IcdCodes { get; set; }  // JSON array
    public string? CptCodes { get; set; }  // JSON array

    // Foreign keys
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public Guid EmployerId { get; set; }
    public Employer Employer { get; set; } = null!;

    // Navigation
    public Payment? Payment { get; set; }
    
    public ICollection<ClaimDocument> Documents { get; set; } = new List<ClaimDocument>();
    public ICollection<ClaimActivityLog> ActivityLogs { get; set; } = new List<ClaimActivityLog>();
}
