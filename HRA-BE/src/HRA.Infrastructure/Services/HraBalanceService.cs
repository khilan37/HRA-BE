using HRA.Application.DTOs.HraBalances;
using HRA.Application.Interfaces;
using HRA.Domain.Entities;
using HRA.Domain.Interfaces;

namespace HRA.Infrastructure.Services;

public class HraBalanceService : IHraBalanceService
{
    private readonly IRepository<HraBalance> _balanceRepo;
    private readonly IRepository<Employee> _employeeRepo;

    public HraBalanceService(IRepository<HraBalance> balanceRepo, IRepository<Employee> employeeRepo)
    {
        _balanceRepo = balanceRepo;
        _employeeRepo = employeeRepo;
    }

    public async Task<HraBalanceResponse> GetBalanceAsync(Guid employeeId, int? planYear = null)
    {
        var year = planYear ?? DateTime.UtcNow.Year;
        
        // Scan for an active financial tracker
        var balance = (await _balanceRepo.FindAsync(b => b.EmployeeId == employeeId && b.PlanYear == year)).FirstOrDefault();
        
        if (balance == null)
        {
            // Auto-provision an empty balance for the employee natively if their HraPlan lacks state tracking
            var employee = await _employeeRepo.GetByIdAsync(employeeId) ?? throw new InvalidOperationException("Employee not found.");
            
            balance = new HraBalance 
            {
                EmployeeId = employeeId,
                EmployerId = employee.EmployerId,
                PlanYear = year,
                AnnualLimit = 4800, // Hardcoded sandbox limit; dynamically linked in Phase 3 later
                AmountUsed = 0,
                AmountPending = 0,
                AmountAvailable = 4800,
                LastUpdated = DateTime.UtcNow
            };
            await _balanceRepo.AddAsync(balance);
        }

        return new HraBalanceResponse
        {
            EmployeeId = balance.EmployeeId,
            PlanYear = balance.PlanYear,
            AnnualLimit = balance.AnnualLimit,
            AmountUsed = balance.AmountUsed,
            AmountPending = balance.AmountPending,
            AmountAvailable = balance.AmountAvailable,
            LastUpdated = balance.LastUpdated
        };
    }
}
