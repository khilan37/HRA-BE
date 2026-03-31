namespace HRA.Application.Interfaces;

public interface IHraLedgerService
{
    Task<decimal> GetBalanceAsync(Guid employeeId);
    Task RecordContributionAsync(Guid employeeId, decimal amount, string description);
    Task RecordClaimDebitAsync(Guid employeeId, Guid claimId, decimal amount);
    Task ReverseClaimDebitAsync(Guid employeeId, Guid claimId, decimal amount, string reason);
}
