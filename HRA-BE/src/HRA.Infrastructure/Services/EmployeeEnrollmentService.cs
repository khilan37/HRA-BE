using HRA.Application.DTOs.Insurance;
using HRA.Application.Interfaces;
using HRA.Domain.Entities;
using HRA.Domain.Enums;
using HRA.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HRA.Infrastructure.Services;

public class EmployeeEnrollmentService : IEmployeeEnrollmentService
{
    private readonly HraDbContext _db;

    public EmployeeEnrollmentService(HraDbContext db)
    {
        _db = db;
    }

    public async Task<EmployeeEnrollmentResponse> GetCurrentEnrollmentAsync(Guid employeeId, CancellationToken cancellationToken = default)
    {
        var employee = await GetEmployeeAsync(employeeId, cancellationToken);
        var requiresAcaCoverage = await RequiresAcaCoverageAsync(employee, cancellationToken);

        var enrollment = await _db.EmployeeInsuranceEnrollments
            .Where(e => e.EmployeeId == employeeId)
            .OrderByDescending(e => e.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (enrollment == null)
        {
            await UpdateEmployeeCoverageFlagsAsync(employee, null, requiresAcaCoverage, cancellationToken);
            return BuildEmptyResponse(requiresAcaCoverage);
        }

        if (enrollment.Status == EnrollmentStatus.Active &&
            enrollment.CoverageEndDate.HasValue &&
            enrollment.CoverageEndDate.Value.Date < DateTime.UtcNow.Date)
        {
            enrollment.Status = EnrollmentStatus.Expired;
            await _db.SaveChangesAsync(cancellationToken);
        }

        await UpdateEmployeeCoverageFlagsAsync(employee, enrollment, requiresAcaCoverage, cancellationToken);
        return MapToResponse(enrollment, requiresAcaCoverage);
    }

    public async Task<EmployeeEnrollmentResponse> SelectPlanAsync(Guid employeeId, SelectEmployeePlanRequest request, CancellationToken cancellationToken = default)
    {
        var employee = await GetEmployeeAsync(employeeId, cancellationToken);
        var requiresAcaCoverage = await RequiresAcaCoverageAsync(employee, cancellationToken);

        var currentEnrollments = await _db.EmployeeInsuranceEnrollments
            .Where(e => e.EmployeeId == employeeId &&
                        (e.Status == EnrollmentStatus.Pending || e.Status == EnrollmentStatus.Active))
            .ToListAsync(cancellationToken);

        foreach (var current in currentEnrollments)
        {
            current.Status = EnrollmentStatus.Expired;
            current.CoverageEndDate ??= DateTime.UtcNow.Date;
        }

        var status = request.AttestAcaCoverage ? EnrollmentStatus.Active : EnrollmentStatus.Pending;
        DateTime? attestedAt = request.AttestAcaCoverage ? DateTime.UtcNow : null;

        var enrollment = new EmployeeInsuranceEnrollment
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            MarketplacePlanId = request.PlanId.Trim(),
            CarrierName = request.CarrierName.Trim(),
            PlanName = request.PlanName.Trim(),
            MetalLevel = request.MetalLevel.Trim(),
            MonthlyPremium = request.MonthlyPremium,
            HouseholdSize = request.HouseholdSize,
            HouseholdIncome = request.HouseholdIncome,
            CoverageStartDate = DateTime.SpecifyKind(request.CoverageStartDate, DateTimeKind.Utc),
            AttestedAt = attestedAt,
            Status = status
        };

        employee.HasDependents = request.HouseholdSize > 1;

        _db.EmployeeInsuranceEnrollments.Add(enrollment);
        await UpdateEmployeeCoverageFlagsAsync(employee, enrollment, requiresAcaCoverage, cancellationToken, saveChanges: false);
        await _db.SaveChangesAsync(cancellationToken);

        return MapToResponse(enrollment, requiresAcaCoverage);
    }

    public async Task<EmployeeEnrollmentResponse> UploadProofAsync(Guid employeeId, Guid enrollmentId, string fileName, string blobUrl, CancellationToken cancellationToken = default)
    {
        var employee = await GetEmployeeAsync(employeeId, cancellationToken);
        var requiresAcaCoverage = await RequiresAcaCoverageAsync(employee, cancellationToken);

        var enrollment = await _db.EmployeeInsuranceEnrollments
            .FirstOrDefaultAsync(e => e.Id == enrollmentId && e.EmployeeId == employeeId, cancellationToken)
            ?? throw new InvalidOperationException("Enrollment record not found.");

        enrollment.ProofFileName = fileName;
        enrollment.ProofDocumentUrl = blobUrl;

        await _db.SaveChangesAsync(cancellationToken);
        return MapToResponse(enrollment, requiresAcaCoverage);
    }

    public async Task<bool> HasActiveCoverageAsync(Guid employeeId, CancellationToken cancellationToken = default)
    {
        var employee = await GetEmployeeAsync(employeeId, cancellationToken);
        if (!await RequiresAcaCoverageAsync(employee, cancellationToken))
        {
            return true;
        }

        var today = DateTime.UtcNow.Date;
        return await _db.EmployeeInsuranceEnrollments.AnyAsync(
            e => e.EmployeeId == employeeId &&
                 e.Status == EnrollmentStatus.Active &&
                 e.CoverageStartDate.Date <= today &&
                 (!e.CoverageEndDate.HasValue || e.CoverageEndDate.Value.Date >= today),
            cancellationToken);
    }

    private async Task<Employee> GetEmployeeAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        return await _db.Employees.FirstOrDefaultAsync(e => e.Id == employeeId, cancellationToken)
            ?? throw new InvalidOperationException("Employee record not found.");
    }

    private async Task<bool> RequiresAcaCoverageAsync(Employee employee, CancellationToken cancellationToken)
    {
        if (!employee.HraPlanId.HasValue)
        {
            return false;
        }

        var plan = await _db.HraPlans.FirstOrDefaultAsync(p => p.Id == employee.HraPlanId.Value, cancellationToken);
        return plan?.PlanType == HraPlanType.ICHRA;
    }

    private async Task UpdateEmployeeCoverageFlagsAsync(
        Employee employee,
        EmployeeInsuranceEnrollment? enrollment,
        bool requiresAcaCoverage,
        CancellationToken cancellationToken,
        bool saveChanges = true)
    {
        var hasCoverage = enrollment != null &&
                          enrollment.Status == EnrollmentStatus.Active &&
                          enrollment.CoverageStartDate.Date <= DateTime.UtcNow.Date &&
                          (!enrollment.CoverageEndDate.HasValue || enrollment.CoverageEndDate.Value.Date >= DateTime.UtcNow.Date);

        employee.HasAcaCoverage = requiresAcaCoverage ? hasCoverage : employee.HasAcaCoverage || hasCoverage;
        employee.AcaAttestationDate = hasCoverage ? enrollment?.AttestedAt : null;

        if (saveChanges)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
    }

    private static EmployeeEnrollmentResponse BuildEmptyResponse(bool requiresAcaCoverage)
    {
        return new EmployeeEnrollmentResponse
        {
            Status = "NotStarted",
            RequiresAcaCoverage = requiresAcaCoverage,
            CanSubmitClaims = !requiresAcaCoverage
        };
    }

    private static EmployeeEnrollmentResponse MapToResponse(EmployeeInsuranceEnrollment enrollment, bool requiresAcaCoverage)
    {
        var canSubmitClaims = !requiresAcaCoverage ||
            (enrollment.Status == EnrollmentStatus.Active &&
             enrollment.CoverageStartDate.Date <= DateTime.UtcNow.Date &&
             (!enrollment.CoverageEndDate.HasValue || enrollment.CoverageEndDate.Value.Date >= DateTime.UtcNow.Date));

        return new EmployeeEnrollmentResponse
        {
            EnrollmentId = enrollment.Id,
            Status = enrollment.Status.ToString(),
            RequiresAcaCoverage = requiresAcaCoverage,
            CanSubmitClaims = canSubmitClaims,
            MarketplacePlanId = enrollment.MarketplacePlanId,
            CarrierName = enrollment.CarrierName,
            PlanName = enrollment.PlanName,
            MetalLevel = enrollment.MetalLevel,
            MonthlyPremium = enrollment.MonthlyPremium,
            CoverageStartDate = enrollment.CoverageStartDate,
            CoverageEndDate = enrollment.CoverageEndDate,
            AttestedAt = enrollment.AttestedAt,
            ProofDocumentUrl = enrollment.ProofDocumentUrl,
            ProofFileName = enrollment.ProofFileName
        };
    }
}
