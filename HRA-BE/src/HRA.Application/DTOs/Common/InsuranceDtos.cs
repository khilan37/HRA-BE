namespace HRA.Application.DTOs.Common;

public record PlanOptionDto(
    string PlanId,
    string Name,
    string Carrier,
    string MetalLevel,
    decimal MonthlyPremium,
    decimal Deductible,
    decimal OutOfPocketMax,
    bool IsHsaEligible,
    bool IsSubsidyEligible,
    string NetworkType);

public record PlanSearchResponse(IReadOnlyList<PlanOptionDto> Plans, DateTime RetrievedAt);

public record EligibilityCheckRequest(
    string ZipCode,
    string State,
    int HouseholdSize,
    decimal? HouseholdIncome,
    DateTime? CoverageStartDate);

public record EligibilityCheckResponse(bool IsEligible, string? Reason);

public record EnrollmentRequest(
    string PlanId,
    Guid EmployeeId,
    string SubscriberFirstName,
    string SubscriberLastName,
    string Email,
    string Phone,
    string Address,
    string City,
    string State,
    string ZipCode,
    int HouseholdSize,
    decimal? HouseholdIncome);

public record EnrollmentResponse(string EnrollmentId, string Status, string? Notes = null);

// ── SEP (Special Enrollment Period) ──
public record SepCheckRequest(
    Guid EmployeeId,
    string ZipCode,
    string State,
    string QualifyingEvent,
    DateTime EventDate);

public record SepCheckResponse(
    bool IsEligible,
    string? SepType,
    DateTime? WindowStart,
    DateTime? WindowEnd,
    string? Reason);
