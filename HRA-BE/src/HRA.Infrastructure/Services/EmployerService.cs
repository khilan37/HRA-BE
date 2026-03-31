using System.Text.Json;
using HRA.Application.DTOs.Employer;
using HRA.Application.Interfaces;
using HRA.Domain.Entities;
using HRA.Domain.Interfaces;

namespace HRA.Infrastructure.Services;

public class EmployerService : IEmployerService
{
    private readonly IRepository<Employer> _employerRepo;
    private readonly IRepository<HraPlan> _planRepo;
    private readonly IRepository<Employee> _employeeRepo;

    public EmployerService(
        IRepository<Employer> employerRepo,
        IRepository<HraPlan> planRepo,
        IRepository<Employee> employeeRepo)
    {
        _employerRepo = employerRepo;
        _planRepo = planRepo;
        _employeeRepo = employeeRepo;
    }

    public async Task<EmployerResponse> CreateEmployerAsync(CreateEmployerRequest request)
    {
        // Check EIN uniqueness
        var exists = await _employerRepo.ExistsAsync(e => e.EIN == request.EIN);
        if (exists)
            throw new InvalidOperationException("An employer with this EIN already exists.");

        var employer = new Employer
        {
            CompanyName = request.CompanyName,
            EIN = request.EIN,
            Address = request.Address,
            City = request.City,
            State = request.State,
            ZipCode = request.ZipCode,
            Phone = request.Phone,
            ContactEmail = request.ContactEmail,
            ContactName = request.ContactName,
            FullTimeEmployeeCount = request.FullTimeEmployeeCount,
            IsALE = request.FullTimeEmployeeCount >= 50
        };

        await _employerRepo.AddAsync(employer);
        return await MapToResponse(employer);
    }

    public async Task<EmployerResponse> GetEmployerAsync(Guid employerId)
    {
        var employer = await _employerRepo.GetByIdAsync(employerId)
            ?? throw new InvalidOperationException("Employer not found.");
        return await MapToResponse(employer);
    }

    public async Task<EmployerResponse> UpdateEmployerAsync(Guid employerId, CreateEmployerRequest request)
    {
        var employer = await _employerRepo.GetByIdAsync(employerId)
            ?? throw new InvalidOperationException("Employer not found.");

        employer.CompanyName = request.CompanyName;
        employer.Address = request.Address;
        employer.City = request.City;
        employer.State = request.State;
        employer.ZipCode = request.ZipCode;
        employer.Phone = request.Phone;
        employer.ContactEmail = request.ContactEmail;
        employer.ContactName = request.ContactName;
        employer.FullTimeEmployeeCount = request.FullTimeEmployeeCount;
        employer.IsALE = request.FullTimeEmployeeCount >= 50;

        await _employerRepo.UpdateAsync(employer);
        return await MapToResponse(employer);
    }

    public async Task<HraPlanResponse> CreateHraPlanAsync(Guid employerId, CreateHraPlanRequest request)
    {
        var employer = await _employerRepo.GetByIdAsync(employerId)
            ?? throw new InvalidOperationException("Employer not found.");

        // IRS cap validation for QSEHRA (2026 limits)
        if (request.PlanType == Domain.Enums.HraPlanType.QSEHRA)
        {
            const decimal maxSingle2026 = 6150m;
            const decimal maxFamily2026 = 12450m;

            if (request.AnnualCapSingle > maxSingle2026)
                throw new InvalidOperationException($"QSEHRA annual cap for single coverage cannot exceed ${maxSingle2026}.");
            if (request.AnnualCapFamily > maxFamily2026)
                throw new InvalidOperationException($"QSEHRA annual cap for family coverage cannot exceed ${maxFamily2026}.");
        }

        var plan = new HraPlan
        {
            PlanName = request.PlanName,
            PlanType = request.PlanType,
            PlanDescription = request.PlanDescription,
            MonthlyContributionSingle = request.MonthlyContributionSingle,
            MonthlyContributionFamily = request.MonthlyContributionFamily,
            AnnualCapSingle = request.AnnualCapSingle,
            AnnualCapFamily = request.AnnualCapFamily,
            PlanStartDate = request.PlanStartDate,
            PlanEndDate = request.PlanEndDate,
            EligibleExpenseCategories = JsonSerializer.Serialize(request.EligibleExpenseCategories),
            WaitingPeriodDays = request.WaitingPeriodDays,
            AllowRollover = request.AllowRollover,
            MaxRolloverAmount = request.MaxRolloverAmount,
            EmployerId = employerId
        };

        await _planRepo.AddAsync(plan);
        return MapPlanToResponse(plan);
    }

    public async Task<List<HraPlanResponse>> GetEmployerPlansAsync(Guid employerId)
    {
        var plans = await _planRepo.FindAsync(p => p.EmployerId == employerId);
        return plans.Select(MapPlanToResponse).ToList();
    }

    public async Task<HraPlanResponse> GetPlanAsync(Guid planId)
    {
        var plan = await _planRepo.GetByIdAsync(planId)
            ?? throw new InvalidOperationException("Plan not found.");
        return MapPlanToResponse(plan);
    }

    public async Task<HraPlanResponse> UpdatePlanAsync(Guid planId, CreateHraPlanRequest request)
    {
        var plan = await _planRepo.GetByIdAsync(planId)
            ?? throw new InvalidOperationException("Plan not found.");

        plan.PlanName = request.PlanName;
        plan.PlanType = request.PlanType;
        plan.PlanDescription = request.PlanDescription;
        plan.MonthlyContributionSingle = request.MonthlyContributionSingle;
        plan.MonthlyContributionFamily = request.MonthlyContributionFamily;
        plan.AnnualCapSingle = request.AnnualCapSingle;
        plan.AnnualCapFamily = request.AnnualCapFamily;
        plan.PlanStartDate = request.PlanStartDate;
        plan.PlanEndDate = request.PlanEndDate;
        plan.EligibleExpenseCategories = JsonSerializer.Serialize(request.EligibleExpenseCategories);
        plan.WaitingPeriodDays = request.WaitingPeriodDays;
        plan.AllowRollover = request.AllowRollover;
        plan.MaxRolloverAmount = request.MaxRolloverAmount;

        await _planRepo.UpdateAsync(plan);
        return MapPlanToResponse(plan);
    }

    public async Task DeactivatePlanAsync(Guid planId)
    {
        var plan = await _planRepo.GetByIdAsync(planId)
            ?? throw new InvalidOperationException("Plan not found.");
        plan.IsActive = false;
        await _planRepo.UpdateAsync(plan);
    }

    private async Task<EmployerResponse> MapToResponse(Employer employer)
    {
        var employees = await _employeeRepo.FindAsync(e => e.EmployerId == employer.Id && e.IsActive);
        var plans = await _planRepo.FindAsync(p => p.EmployerId == employer.Id && p.IsActive);

        return new EmployerResponse
        {
            Id = employer.Id,
            CompanyName = employer.CompanyName,
            EIN = employer.EIN,
            Address = employer.Address,
            City = employer.City,
            State = employer.State,
            ZipCode = employer.ZipCode,
            Phone = employer.Phone,
            ContactEmail = employer.ContactEmail,
            ContactName = employer.ContactName,
            FullTimeEmployeeCount = employer.FullTimeEmployeeCount,
            IsALE = employer.IsALE,
            ActiveEmployeeCount = employees.Count,
            ActivePlanCount = plans.Count
        };
    }

    private static HraPlanResponse MapPlanToResponse(HraPlan plan)
    {
        return new HraPlanResponse
        {
            Id = plan.Id,
            PlanName = plan.PlanName,
            PlanType = plan.PlanType,
            PlanTypeName = plan.PlanType.ToString(),
            PlanDescription = plan.PlanDescription,
            MonthlyContributionSingle = plan.MonthlyContributionSingle,
            MonthlyContributionFamily = plan.MonthlyContributionFamily,
            AnnualCapSingle = plan.AnnualCapSingle,
            AnnualCapFamily = plan.AnnualCapFamily,
            PlanStartDate = plan.PlanStartDate,
            PlanEndDate = plan.PlanEndDate,
            IsActive = plan.IsActive
        };
    }
}
