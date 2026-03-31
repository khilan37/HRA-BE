using HRA.Domain.Common;
using HRA.Domain.Enums;

namespace HRA.Domain.Entities;

/// <summary>
/// Employer-managed invitation that allows an employee to onboard into the HRA platform.
/// </summary>
public class Invitation : BaseEntity
{
    public Guid EmployerId { get; set; }
    public Employer Employer { get; set; } = null!;

    public string InvitedByUserId { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string EmployeeEmail { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public EmploymentType EmploymentType { get; set; } = EmploymentType.FullTime;
    public string JobTitle { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public string HraPlanTier { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public DateTime TokenExpiresAt { get; set; }
    public InvitationStatus Status { get; set; } = InvitationStatus.Pending;
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    public DateTime? AcceptedAt { get; set; }
    public DateTime? ResentAt { get; set; }
    public int ResentCount { get; set; }
    public DateTime? CancelledAt { get; set; }
}
