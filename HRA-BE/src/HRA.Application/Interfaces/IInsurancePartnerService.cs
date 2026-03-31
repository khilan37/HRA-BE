using HRA.Application.DTOs.Common;
using HRA.Application.DTOs.Insurance;

namespace HRA.Application.Interfaces;

/// <summary>
/// Abstraction over ACA marketplace partner (HealthSherpa in Phase 1).
/// </summary>
public interface IInsurancePartnerService
{
    Task<PlanSearchResponse> SearchPlansAsync(PlanSearchRequest request, CancellationToken cancellationToken = default);
    Task<EligibilityCheckResponse> CheckEligibilityAsync(EligibilityCheckRequest request, CancellationToken cancellationToken = default);
    Task<EnrollmentResponse> SubmitEnrollmentAsync(EnrollmentRequest request, CancellationToken cancellationToken = default);
    Task<SepCheckResponse> CheckSepEligibilityAsync(SepCheckRequest request, CancellationToken cancellationToken = default);
}
