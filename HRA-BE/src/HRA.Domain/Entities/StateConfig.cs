using HRA.Domain.Common;

namespace HRA.Domain.Entities;

/// <summary>
/// Stores state-specific disclosures and EOB template text.
/// </summary>
public class StateConfig : BaseEntity
{
    public string StateCode { get; set; } = string.Empty; // e.g., "TX"
    public string EobDisclosure { get; set; } = string.Empty;
    public string SurpriseBillingNotice { get; set; } = string.Empty;
    public DateTime EffectiveDate { get; set; } = DateTime.UtcNow;
    public string Version { get; set; } = "v1";
    public bool IsActive { get; set; } = true;
}
