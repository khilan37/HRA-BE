using HRA.Application.DTOs.Claims;

namespace HRA.Application.Interfaces;

public interface IClaimService
{
    Task<ClaimResponse> SubmitClaimAsync(Guid employeeId, SubmitClaimRequest request);
    Task<ClaimResponse> GetClaimAsync(Guid claimId);
    Task<ClaimListResponse> GetEmployeeClaimsAsync(Guid employeeId, int page = 1, int pageSize = 20);
    Task<ClaimListResponse> GetEmployerClaimsAsync(Guid employerId, int page = 1, int pageSize = 20, string? status = null);
    Task<ClaimResponse> ReviewClaimAsync(Guid claimId, ReviewClaimRequest request, string reviewerId);
    Task<EmployeeDashboardResponse> GetEmployeeDashboardAsync(Guid employeeId);
    Task UploadReceiptAsync(Guid claimId, string fileName, string blobUrl);
}
