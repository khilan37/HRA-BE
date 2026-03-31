namespace HRA.Application.DTOs.Insurance;

public record PlanSearchRequest(
    string ZipCode,
    string State,
    int HouseholdSize,
    decimal? HouseholdIncome = null,
    DateTime? CoverageStartDate = null);
