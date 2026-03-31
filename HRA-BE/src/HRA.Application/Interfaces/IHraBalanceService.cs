using HRA.Application.DTOs.HraBalances;

namespace HRA.Application.Interfaces;

public interface IHraBalanceService
{
    /// <summary>
    /// Computes and returns the highly-accurate real-time transactional balance for an Employee HRA Plan.
    /// </summary>
    Task<HraBalanceResponse> GetBalanceAsync(Guid employeeId, int? planYear = null);
}
