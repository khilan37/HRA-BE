using HRA.Domain.Enums;

namespace HRA.Application.DTOs.Employer;

public class CreateEmployerRequest
{
    public string CompanyName { get; set; } = string.Empty;
    public string EIN { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string ZipCode { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;
    public string ContactName { get; set; } = string.Empty;
    public int FullTimeEmployeeCount { get; set; }
}

public class EmployerResponse
{
    public Guid Id { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string EIN { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string ZipCode { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;
    public string ContactName { get; set; } = string.Empty;
    public int FullTimeEmployeeCount { get; set; }
    public bool IsALE { get; set; }
    public int ActiveEmployeeCount { get; set; }
    public int ActivePlanCount { get; set; }
}

public class CreateHraPlanRequest
{
    public string PlanName { get; set; } = string.Empty;
    public HraPlanType PlanType { get; set; }
    public string PlanDescription { get; set; } = string.Empty;
    public decimal MonthlyContributionSingle { get; set; }
    public decimal MonthlyContributionFamily { get; set; }
    public decimal AnnualCapSingle { get; set; }
    public decimal AnnualCapFamily { get; set; }
    public DateTime PlanStartDate { get; set; }
    public DateTime PlanEndDate { get; set; }
    public List<ExpenseCategory> EligibleExpenseCategories { get; set; } = new();
    public int WaitingPeriodDays { get; set; } = 0;
    public bool AllowRollover { get; set; } = false;
    public decimal MaxRolloverAmount { get; set; } = 0;
}

public class HraPlanResponse
{
    public Guid Id { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public HraPlanType PlanType { get; set; }
    public string PlanTypeName { get; set; } = string.Empty;
    public string PlanDescription { get; set; } = string.Empty;
    public decimal MonthlyContributionSingle { get; set; }
    public decimal MonthlyContributionFamily { get; set; }
    public decimal AnnualCapSingle { get; set; }
    public decimal AnnualCapFamily { get; set; }
    public DateTime PlanStartDate { get; set; }
    public DateTime PlanEndDate { get; set; }
    public bool IsActive { get; set; }
    public int EnrolledEmployeeCount { get; set; }
}
