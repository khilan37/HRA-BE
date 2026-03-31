using HRA.Domain.Common;
using HRA.Domain.Enums;

namespace HRA.Domain.Entities;

/// <summary>
/// Stores the employee-selected ACA coverage used to satisfy ICHRA requirements.
/// </summary>
public class EmployeeInsuranceEnrollment : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public string MarketplacePlanId { get; set; } = string.Empty;
    public string CarrierName { get; set; } = string.Empty;
    public string PlanName { get; set; } = string.Empty;
    public string MetalLevel { get; set; } = string.Empty;
    public decimal MonthlyPremium { get; set; }
    public int HouseholdSize { get; set; } = 1;
    public decimal? HouseholdIncome { get; set; }
    public DateTime CoverageStartDate { get; set; }
    public DateTime? CoverageEndDate { get; set; }
    public DateTime? AttestedAt { get; set; }
    public EnrollmentStatus Status { get; set; } = EnrollmentStatus.Pending;
    public string? ProofDocumentUrl { get; set; }
    public string? ProofFileName { get; set; }
}
