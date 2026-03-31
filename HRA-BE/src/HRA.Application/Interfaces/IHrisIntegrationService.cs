using HRA.Application.DTOs.Hris;

namespace HRA.Application.Interfaces;

public interface IHrisIntegrationService
{
    Task<HrisSyncResult> SyncEmployerRosterAsync(HrisSyncRequest request, CancellationToken cancellationToken = default);
    Task<HrisRosterResponse> GetEmployeeRosterAsync(HrisRosterRequest request, CancellationToken cancellationToken = default);
    Task HandleWebhookAsync(string provider, string payload, string signature, CancellationToken cancellationToken = default);
}
