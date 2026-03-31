using HRA.Application.Interfaces;
using HRA.Domain.Entities;
using HRA.Domain.Interfaces;

namespace HRA.Infrastructure.Services;

public class HraLedgerService : IHraLedgerService
{
    private readonly IRepository<HraLedgerEntry> _ledgerRepo;
    private readonly IRepository<Employee> _employeeRepo;

    public HraLedgerService(IRepository<HraLedgerEntry> ledgerRepo, IRepository<Employee> employeeRepo)
    {
        _ledgerRepo = ledgerRepo;
        _employeeRepo = employeeRepo;
    }

    public async Task<decimal> GetBalanceAsync(Guid employeeId)
    {
        var employee = await _employeeRepo.GetByIdAsync(employeeId)
            ?? throw new InvalidOperationException("Employee not found.");
        return employee.HraBalance;
    }

    public async Task RecordContributionAsync(Guid employeeId, decimal amount, string description)
    {
        var employee = await _employeeRepo.GetByIdAsync(employeeId)
            ?? throw new InvalidOperationException("Employee not found.");

        employee.HraBalance += amount;
        var newBalance = employee.HraBalance;

        var entry = new HraLedgerEntry
        {
            EmployeeId = employeeId,
            TransactionType = "Contribution",
            Amount = amount,
            RunningBalance = newBalance,
            Description = description
        };

        await _ledgerRepo.AddAsync(entry);
        await _employeeRepo.UpdateAsync(employee);
    }

    public async Task RecordClaimDebitAsync(Guid employeeId, Guid claimId, decimal amount)
    {
        var employee = await _employeeRepo.GetByIdAsync(employeeId)
            ?? throw new InvalidOperationException("Employee not found.");

        if (amount > employee.HraBalance)
            throw new InvalidOperationException("Insufficient HRA balance for this claim.");

        employee.HraBalance -= amount;
        var newBalance = employee.HraBalance;

        var entry = new HraLedgerEntry
        {
            EmployeeId = employeeId,
            TransactionType = "ClaimDebit",
            Amount = -amount,
            RunningBalance = newBalance,
            Description = $"Claim debit for claim {claimId}",
            ReferenceId = claimId.ToString()
        };

        await _ledgerRepo.AddAsync(entry);
        await _employeeRepo.UpdateAsync(employee);
    }

    public async Task ReverseClaimDebitAsync(Guid employeeId, Guid claimId, decimal amount, string reason)
    {
        var employee = await _employeeRepo.GetByIdAsync(employeeId)
            ?? throw new InvalidOperationException("Employee not found.");

        employee.HraBalance += amount;
        var newBalance = employee.HraBalance;

        var entry = new HraLedgerEntry
        {
            EmployeeId = employeeId,
            TransactionType = "Adjustment",
            Amount = amount,
            RunningBalance = newBalance,
            Description = $"Reversal for claim {claimId}: {reason}",
            ReferenceId = claimId.ToString()
        };

        await _ledgerRepo.AddAsync(entry);
        await _employeeRepo.UpdateAsync(employee);
    }
}
