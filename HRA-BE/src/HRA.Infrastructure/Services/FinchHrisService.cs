using HRA.Application.DTOs.Hris;
using HRA.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace HRA.Infrastructure.Services;

/// <summary>
/// Finch HRIS integration stub.
/// Contract coverage: roster sync, roster pull, dependent data, webhooks, plan eligibility dates.
/// Finch sandbox targets: Gusto, ADP Workforce, BambooHR (Phase 1).
/// Replace stubbed data with Finch sandbox API calls once API key is provisioned.
/// </summary>
public class FinchHrisService : IHrisIntegrationService
{
    private readonly ILogger<FinchHrisService> _logger;

    public FinchHrisService(ILogger<FinchHrisService> logger)
    {
        _logger = logger;
    }

    public Task<HrisSyncResult> SyncEmployerRosterAsync(HrisSyncRequest request, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Finch roster sync for employer {Employer} via {Provider}", request.EmployerId, request.Provider);

        var result = new HrisSyncResult(
            EmployeesSynced: 5,
            DependentsSynced: 8,
            Warnings: new List<string>());

        return Task.FromResult(result);
    }

    public Task<HrisRosterResponse> GetEmployeeRosterAsync(HrisRosterRequest request, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Finch roster pull for employer {Employer}", request.EmployerId);

        var employees = new List<HrisEmployeeDto>
        {
            new("FINCH-E001", "Alice",   "Johnson",  "alice@acme.com",   "555-0101", new DateTime(1988, 3, 15), "TX", "Engineering", new DateTime(2022, 1, 10), null, "Active"),
            new("FINCH-E002", "Bob",     "Martinez", "bob@acme.com",     "555-0102", new DateTime(1990, 7, 22), "TX", "Sales",       new DateTime(2021, 6, 1),  null, "Active"),
            new("FINCH-E003", "Carol",   "Chen",     "carol@acme.com",   "555-0103", new DateTime(1985, 11, 8), "CA", "HR",          new DateTime(2020, 3, 15), null, "Active"),
            new("FINCH-E004", "David",   "Smith",    "david@acme.com",   "555-0104", new DateTime(1992, 5, 30), "TX", "Engineering", new DateTime(2023, 9, 1),  null, "Active"),
            new("FINCH-E005", "Eva",     "Wilson",   "eva@acme.com",     "555-0105", new DateTime(1995, 1, 12), "NY", "Marketing",   new DateTime(2019, 11, 5), new DateTime(2024, 8, 30), "Terminated")
        };

        var dependents = new List<HrisDependentDto>
        {
            new("FINCH-D001", "James",   "Johnson",  new DateTime(2015, 6, 20), "Child"),
            new("FINCH-D002", "Sarah",   "Johnson",  new DateTime(1989, 9, 5),  "Spouse"),
            new("FINCH-D003", "Maria",   "Martinez", new DateTime(1991, 2, 14), "Spouse"),
            new("FINCH-D004", "Lily",    "Martinez", new DateTime(2018, 12, 1), "Child"),
            new("FINCH-D005", "Wei",     "Chen",     new DateTime(1987, 4, 10), "Spouse"),
            new("FINCH-D006", "Michael", "Chen",     new DateTime(2012, 8, 25), "Child"),
            new("FINCH-D007", "Emma",    "Smith",    new DateTime(2020, 3, 18), "Child"),
            new("FINCH-D008", "Tom",     "Smith",    new DateTime(1993, 7, 7),  "Spouse")
        };

        return Task.FromResult(new HrisRosterResponse(employees, dependents, DateTime.UtcNow));
    }

    public Task HandleWebhookAsync(string provider, string payload, string signature, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Finch webhook from {Provider} (sig={Sig}): {Payload}", provider, signature, payload);
        // Stub: In production, validate signature via Finch HMAC, then parse new_hire / termination events
        return Task.CompletedTask;
    }
}
