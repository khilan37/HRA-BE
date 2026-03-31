namespace HRA.Application.DTOs.Hris;

public record HrisSyncRequest(Guid EmployerId, string Provider = "Finch");

public record HrisEmployeeDto(
    string ExternalId,
    string FirstName,
    string LastName,
    string Email,
    string Phone,
    DateTime DateOfBirth,
    string WorkState,
    string Department,
    DateTime HireDate,
    DateTime? TerminationDate,
    string Status);

public record HrisDependentDto(
    string ExternalId,
    string FirstName,
    string LastName,
    DateTime DateOfBirth,
    string Relationship);

public record HrisSyncResult(int EmployeesSynced, int DependentsSynced, IReadOnlyList<string> Warnings);

// ── Roster pull ──
public record HrisRosterRequest(Guid EmployerId, string Provider = "Finch");

public record HrisRosterResponse(
    IReadOnlyList<HrisEmployeeDto> Employees,
    IReadOnlyList<HrisDependentDto> Dependents,
    DateTime RetrievedAt);

// ── Plan eligibility ──
public record HrisEligibilityDate(
    string EmployeeExternalId,
    DateTime EligibilityStart,
    DateTime? EligibilityEnd,
    string Status);
