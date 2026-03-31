using HRA.Domain.Common;
using HRA.Domain.Enums;

namespace HRA.Domain.Entities;

/// <summary>
/// Represents an HRA plan configured by an employer.
/// Supports ICHRA, QSEHRA, and GCHRA plan types.
/// </summary>
public class HraPlan : BaseEntity
{
    public string PlanName { get; set; } = string.Empty;
    public HraPlanType PlanType { get; set; }
    public string PlanDescription { get; set; } = string.Empty;

    // IRS contribution limits
    public decimal MonthlyContributionSingle { get; set; }
    public decimal MonthlyContributionFamily { get; set; }
    public decimal AnnualCapSingle { get; set; }
    public decimal AnnualCapFamily { get; set; }

    // Plan period
    public DateTime PlanStartDate { get; set; }
    public DateTime PlanEndDate { get; set; }
    public bool IsActive { get; set; } = true;

    // Eligible expense configuration
    public string EligibleExpenseCategories { get; set; } = string.Empty; // JSON array of ExpenseCategory values

    // Waiting period (days before new employee is eligible)
    public int WaitingPeriodDays { get; set; } = 0;

    // Rollover
    public bool AllowRollover { get; set; } = false;
    public decimal MaxRolloverAmount { get; set; } = 0;

    // Foreign keys
    public Guid EmployerId { get; set; }
    public Employer Employer { get; set; } = null!;

    // Navigation
    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
}
