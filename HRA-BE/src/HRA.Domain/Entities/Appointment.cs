using HRA.Domain.Common;
using HRA.Domain.Enums;

namespace HRA.Domain.Entities;

/// <summary>
/// Represents an appointment booked through an external partner (e.g., Zocdoc).
/// </summary>
public class Appointment : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public string ProviderExternalId { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string TimeZone { get; set; } = "America/New_York";

    public DateTime StartTimeUtc { get; set; }
    public DateTime EndTimeUtc { get; set; }

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;
    public AppointmentSource Source { get; set; } = AppointmentSource.Zocdoc;

    public string BookingReference { get; set; } = string.Empty;
    public bool EligibilityPrechecked { get; set; }
    public string? Notes { get; set; }
}
