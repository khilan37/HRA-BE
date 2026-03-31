namespace HRA.Application.DTOs.HraBalances;

public class HraBalanceResponse
{
    public Guid EmployeeId { get; set; }
    public int PlanYear { get; set; }
    public decimal AnnualLimit { get; set; }
    public decimal AmountUsed { get; set; }
    public decimal AmountPending { get; set; }
    public decimal AmountAvailable { get; set; }
    public DateTime LastUpdated { get; set; }
}
