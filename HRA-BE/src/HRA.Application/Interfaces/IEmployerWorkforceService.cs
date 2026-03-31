using HRA.Application.DTOs.Employer;

namespace HRA.Application.Interfaces;

public interface IEmployerWorkforceService
{
    Task<Guid> InviteEmployeeAsync(Guid employerId, string invitedByUserId, InviteEmployeeRequest request);
    Task<List<InvitationListItemResponse>> GetInvitationsAsync(Guid employerId);
    Task ResendInvitationAsync(Guid employerId, Guid invitationId, string requestedByUserId);
    Task CancelInvitationAsync(Guid employerId, Guid invitationId, string requestedByUserId);
    Task<EmployerEmployeeListResponse> GetEmployeesAsync(Guid employerId, string? search, string? invitationStatus, string? department, string? employmentType);
    Task<EmployerEmployeeDetailResponse> GetEmployeeAsync(Guid employerId, Guid employeeId);
    Task<EmployerEmployeeDetailResponse> UpdateEmployeeAsync(Guid employerId, Guid employeeId, UpdateEmployerEmployeeRequest request);
    Task DeactivateEmployeeAsync(Guid employerId, Guid employeeId, string actorUserId);
    Task ReactivateEmployeeAsync(Guid employerId, Guid employeeId, string actorUserId);
}
