using HRA.Domain.Common;

namespace HRA.Domain.Entities;

/// <summary>
/// Represents a company/employer that sponsors HRA plans for employees.
/// </summary>
public class Employer : BaseEntity
{
    public string CompanyName { get; set; } = string.Empty;
    public string EIN { get; set; } = string.Empty; // Employer Identification Number
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string ZipCode { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;
    public string ContactName { get; set; } = string.Empty;
    public int FullTimeEmployeeCount { get; set; }
    public bool IsALE { get; set; } // Applicable Large Employer (50+ FTE)

    // Navigation properties
    public ICollection<HraPlan> HraPlans { get; set; } = new List<HraPlan>();
    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
}
