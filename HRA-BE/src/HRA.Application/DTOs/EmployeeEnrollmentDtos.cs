using System.ComponentModel.DataAnnotations;

namespace HRA.Application.DTOs.Insurance;

public class SelectEmployeePlanRequest
{
    [Required]
    public string PlanId { get; set; } = string.Empty;

    [Required]
    public string CarrierName { get; set; } = string.Empty;

    [Required]
    public string PlanName { get; set; } = string.Empty;

    [Required]
    public string MetalLevel { get; set; } = string.Empty;

    [Range(0, 1000000)]
    public decimal MonthlyPremium { get; set; }

    [Required]
    public DateTime CoverageStartDate { get; set; }

    [Range(1, 25)]
    public int HouseholdSize { get; set; } = 1;

    public decimal? HouseholdIncome { get; set; }
    public bool AttestAcaCoverage { get; set; }
}

public class EmployeeEnrollmentResponse
{
    public Guid? EnrollmentId { get; set; }
    public string Status { get; set; } = "NotStarted";
    public bool RequiresAcaCoverage { get; set; }
    public bool CanSubmitClaims { get; set; }
    public string? MarketplacePlanId { get; set; }
    public string? CarrierName { get; set; }
    public string? PlanName { get; set; }
    public string? MetalLevel { get; set; }
    public decimal? MonthlyPremium { get; set; }
    public DateTime? CoverageStartDate { get; set; }
    public DateTime? CoverageEndDate { get; set; }
    public DateTime? AttestedAt { get; set; }
    public string? ProofDocumentUrl { get; set; }
    public string? ProofFileName { get; set; }
}
