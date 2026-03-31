using HRA.Domain.Common;

namespace HRA.Domain.Entities;

/// <summary>
/// Represents a dependent of an employee (spouse, child).
/// </summary>
public class Dependent : BaseEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string Relationship { get; set; } = string.Empty; // Spouse, Child, etc.
    public string SSNLastFour { get; set; } = string.Empty;

    // Foreign key
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
}
