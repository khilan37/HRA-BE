using HRA.Application.DTOs.Employer;

namespace HRA.Application.Interfaces;

public interface IEmployerService
{
    Task<EmployerResponse> CreateEmployerAsync(CreateEmployerRequest request);
    Task<EmployerResponse> GetEmployerAsync(Guid employerId);
    Task<EmployerResponse> UpdateEmployerAsync(Guid employerId, CreateEmployerRequest request);
    Task<HraPlanResponse> CreateHraPlanAsync(Guid employerId, CreateHraPlanRequest request);
    Task<List<HraPlanResponse>> GetEmployerPlansAsync(Guid employerId);
    Task<HraPlanResponse> GetPlanAsync(Guid planId);
    Task<HraPlanResponse> UpdatePlanAsync(Guid planId, CreateHraPlanRequest request);
    Task DeactivatePlanAsync(Guid planId);
}
