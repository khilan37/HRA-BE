using HRA.Application.DTOs.Insurance;

namespace HRA.Application.Interfaces;

public interface IEmployeeEnrollmentService
{
    Task<EmployeeEnrollmentResponse> GetCurrentEnrollmentAsync(Guid employeeId, CancellationToken cancellationToken = default);
    Task<EmployeeEnrollmentResponse> SelectPlanAsync(Guid employeeId, SelectEmployeePlanRequest request, CancellationToken cancellationToken = default);
    Task<EmployeeEnrollmentResponse> UploadProofAsync(Guid employeeId, Guid enrollmentId, string fileName, string blobUrl, CancellationToken cancellationToken = default);
    Task<bool> HasActiveCoverageAsync(Guid employeeId, CancellationToken cancellationToken = default);
}
