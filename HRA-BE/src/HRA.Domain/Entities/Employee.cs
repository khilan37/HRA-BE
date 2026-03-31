using HRA.Domain.Common;
using HRA.Domain.Enums;

namespace HRA.Domain.Entities;

/// <summary>
/// Represents an employee enrolled in an HRA plan.
/// Links to ASP.NET Identity user via UserId.
/// </summary>
public class Employee : BaseEntity
{
    // Identity link
    public string UserId { get; set; } = string.Empty; // FK to ApplicationUser (ASP.NET Identity)

    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string WorkEmail { get; set; } = string.Empty;
    public string PersonalEmail { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string SSNLastFour { get; set; } = string.Empty; // Only last 4 digits stored
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string ZipCode { get; set; } = string.Empty;

    // Employment
    public DateTime HireDate { get; set; }
    public DateTime? TerminationDate { get; set; }
    public bool IsActive { get; set; } = true;
    public Guid? InvitationId { get; set; }
    public string InvitedBy { get; set; } = string.Empty;
    public DateTime? OnboardedAt { get; set; }
    public EmploymentType EmploymentType { get; set; } = EmploymentType.FullTime;
    public string Department { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public DateTime? WorkStartDate { get; set; }
    public EmployeeAccountStatus Status { get; set; } = EmployeeAccountStatus.Active;

    // HRA
    public decimal HraBalance { get; set; } = 0;
    public bool HasAcaCoverage { get; set; } = false; // ICHRA requires individual ACA coverage attestation
    public DateTime? AcaAttestationDate { get; set; }

    // Coverage tier
    public bool HasDependents { get; set; } = false;

    // Foreign keys
    public Guid EmployerId { get; set; }
    public Employer Employer { get; set; } = null!;

    public Guid? HraPlanId { get; set; }
    public HraPlan? HraPlan { get; set; }
    public Invitation? Invitation { get; set; }

    // Navigation
    public ICollection<Claim> Claims { get; set; } = new List<Claim>();
    public ICollection<HraLedgerEntry> LedgerEntries { get; set; } = new List<HraLedgerEntry>();
    public ICollection<Dependent> Dependents { get; set; } = new List<Dependent>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<EmployeeInsuranceEnrollment> InsuranceEnrollments { get; set; } = new List<EmployeeInsuranceEnrollment>();
}
