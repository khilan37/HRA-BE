using HRA.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace HRA.Application.DTOs.Claims;

public class SubmitClaimRequest
{
    [Required]
    public DateTime ServiceDate { get; set; }

    [Required(ErrorMessage = "Provider Name is strictly required.")]
    [MaxLength(200, ErrorMessage = "Provider Name cannot exceed 200 characters.")]
    public string ProviderName { get; set; } = string.Empty;

    public string? ProviderNPI { get; set; }

    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public ExpenseCategory ExpenseCategory { get; set; }

    [Required]
    [Range(0.01, 1000000, ErrorMessage = "Claimed amount must be greater than $0.00.")]
    public decimal ClaimedAmount { get; set; }

    public Guid? OcrResultId { get; set; }
}

public class ReviewClaimRequest
{
    public ClaimStatus Decision { get; set; } // Approved or Denied
    public decimal? ApprovedAmount { get; set; }
    public string? ReviewNotes { get; set; }
    public string? DenialReason { get; set; }
}

public class ClaimResponse
{
    public Guid Id { get; set; }
    public string ClaimNumber { get; set; } = string.Empty;
    public DateTime ServiceDate { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ExpenseCategory { get; set; } = string.Empty;
    public decimal ClaimedAmount { get; set; }
    public decimal ApprovedAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? DenialReason { get; set; }
    public string? ReviewNotes { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? ReceiptFileName { get; set; }
    public bool IsOcrProcessed { get; set; }
    public decimal? OcrConfidenceScore { get; set; }
    public bool IsFraudFlagged { get; set; }
    public decimal? FraudScore { get; set; }
}

public class ClaimListResponse
{
    public List<ClaimResponse> Claims { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

public class EmployeeDashboardResponse
{
    public decimal HraBalance { get; set; }
    public decimal TotalClaimed { get; set; }
    public decimal TotalApproved { get; set; }
    public decimal TotalPaid { get; set; }
    public int PendingClaimsCount { get; set; }
    public int ApprovedClaimsCount { get; set; }
    public int DeniedClaimsCount { get; set; }
    public List<ClaimResponse> RecentClaims { get; set; } = new();
    public string PlanName { get; set; } = string.Empty;
    public string PlanType { get; set; } = string.Empty;
}
