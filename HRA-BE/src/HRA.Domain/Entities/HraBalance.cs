using HRA.Domain.Common;

namespace HRA.Domain.Entities;

/// <summary>
/// Represents real-time financial limits and utilization of an HRA plan for a specific employee.
/// </summary>
public class HraBalance : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public Guid EmployerId { get; set; }
    public Employer Employer { get; set; } = null!;

    public int PlanYear { get; set; }
    
    // Core financial metrics calculated against the active HRA limits
    public decimal AnnualLimit { get; set; }
    public decimal AmountUsed { get; set; } = 0;
    public decimal AmountPending { get; set; } = 0;
    public decimal AmountAvailable { get; set; } = 0;

    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}
