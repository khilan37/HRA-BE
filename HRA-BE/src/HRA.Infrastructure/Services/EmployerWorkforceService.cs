using System.Security.Cryptography;
using HRA.Application.DTOs.Employer;
using HRA.Application.Interfaces;
using HRA.Domain.Entities;
using HRA.Domain.Enums;
using HRA.Infrastructure.Data;
using HRA.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace HRA.Infrastructure.Services;

public class EmployerWorkforceService : IEmployerWorkforceService
{
    private readonly HraDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IConfiguration _configuration;
    private readonly HRA.Application.Common.Interfaces.IEmailService _emailService;
    private readonly INotificationService _notificationService;

    public EmployerWorkforceService(
        HraDbContext db,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        HRA.Application.Common.Interfaces.IEmailService emailService,
        INotificationService notificationService)
    {
        _db = db;
        _userManager = userManager;
        _configuration = configuration;
        _emailService = emailService;
        _notificationService = notificationService;
    }

    public async Task<Guid> InviteEmployeeAsync(Guid employerId, string invitedByUserId, InviteEmployeeRequest request)
    {
        await SyncInvitationStatusesAsync(employerId);

        var employer = await _db.Employers.FirstOrDefaultAsync(e => e.Id == employerId)
            ?? throw new InvalidOperationException("Employer not found.");

        var normalizedEmail = request.EmployeeWorkEmail.Trim().ToLowerInvariant();
        var hasPendingInvite = await _db.Invitations.AnyAsync(i =>
            i.EmployerId == employerId &&
            i.EmployeeEmail.ToLower() == normalizedEmail &&
            i.Status == InvitationStatus.Pending);

        if (hasPendingInvite)
        {
            throw new InvalidOperationException("A pending invitation already exists for this employee email.");
        }

        var existingEmployee = await _db.Employees.AnyAsync(e =>
            e.EmployerId == employerId &&
            (e.WorkEmail.ToLower() == normalizedEmail || e.Email.ToLower() == normalizedEmail));

        if (existingEmployee)
        {
            throw new InvalidOperationException("This employee has already been onboarded for your company.");
        }

        var invitation = new Invitation
        {
            Id = Guid.NewGuid(),
            EmployerId = employerId,
            InvitedByUserId = invitedByUserId,
            EmployeeName = request.EmployeeName.Trim(),
            EmployeeEmail = request.EmployeeWorkEmail.Trim(),
            Department = request.Department.Trim(),
            EmploymentType = request.EmploymentType,
            JobTitle = request.JobTitle.Trim(),
            StartDate = DateTime.SpecifyKind(request.StartDate, DateTimeKind.Utc),
            HraPlanTier = request.HraPlanTier.Trim(),
            Token = GenerateToken(),
            TokenExpiresAt = DateTime.UtcNow.AddDays(7),
            Status = InvitationStatus.Pending,
            SentAt = DateTime.UtcNow
        };

        _db.Invitations.Add(invitation);
        await AddAuditLogAsync(invitedByUserId, "Invite", "Invitation", invitation.Id.ToString(), request.EmployeeWorkEmail.Trim());
        await _db.SaveChangesAsync();

        await SendInvitationEmailAsync(invitation, employer.CompanyName, false);

        // Notify the employer admin who sent the invitation
        _ = _notificationService.CreateAsync(invitedByUserId, "Invitation Sent", $"Invitation sent to {request.EmployeeName} ({request.EmployeeWorkEmail}).", "InvitationSent", "/employer/employees/invitations");

        return invitation.Id;
    }

    public async Task<List<InvitationListItemResponse>> GetInvitationsAsync(Guid employerId)
    {
        await SyncInvitationStatusesAsync(employerId);

        var invitations = await _db.Invitations
            .Where(i => i.EmployerId == employerId)
            .OrderByDescending(i => i.SentAt)
            .ToListAsync();

        return invitations.Select(MapInvitation).ToList();
    }

    public async Task ResendInvitationAsync(Guid employerId, Guid invitationId, string requestedByUserId)
    {
        await SyncInvitationStatusesAsync(employerId);

        var invitation = await GetEmployerInvitationAsync(employerId, invitationId);
        if (invitation.Status == InvitationStatus.Accepted)
        {
            throw new InvalidOperationException("Accepted invitations cannot be resent.");
        }

        invitation.Token = GenerateToken();
        invitation.TokenExpiresAt = DateTime.UtcNow.AddDays(7);
        invitation.Status = InvitationStatus.Pending;
        invitation.SentAt = DateTime.UtcNow;
        invitation.ResentAt = DateTime.UtcNow;
        invitation.ResentCount += 1;
        invitation.CancelledAt = null;

        await AddAuditLogAsync(requestedByUserId, "Resend", "Invitation", invitation.Id.ToString(), invitation.EmployeeEmail);
        await _db.SaveChangesAsync();

        var employerName = await _db.Employers.Where(e => e.Id == employerId).Select(e => e.CompanyName).FirstAsync();
        await SendInvitationEmailAsync(invitation, employerName, true);
    }

    public async Task CancelInvitationAsync(Guid employerId, Guid invitationId, string requestedByUserId)
    {
        var invitation = await GetEmployerInvitationAsync(employerId, invitationId);
        if (invitation.Status == InvitationStatus.Accepted)
        {
            throw new InvalidOperationException("Accepted invitations cannot be cancelled.");
        }

        invitation.Status = InvitationStatus.Cancelled;
        invitation.CancelledAt = DateTime.UtcNow;

        await AddAuditLogAsync(requestedByUserId, "Cancel", "Invitation", invitation.Id.ToString(), invitation.EmployeeEmail);
        await _db.SaveChangesAsync();
    }

    public async Task<EmployerEmployeeListResponse> GetEmployeesAsync(Guid employerId, string? search, string? invitationStatus, string? department, string? employmentType)
    {
        await SyncInvitationStatusesAsync(employerId);

        var invitations = await _db.Invitations
            .Where(i => i.EmployerId == employerId)
            .OrderByDescending(i => i.SentAt)
            .ToListAsync();

        var employees = await _db.Employees
            .Where(e => e.EmployerId == employerId)
            .ToListAsync();

        var claimCounts = await _db.Claims
            .Where(c => c.EmployerId == employerId)
            .GroupBy(c => c.EmployeeId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        var employeesByInvitationId = employees
            .Where(e => e.InvitationId.HasValue)
            .ToDictionary(e => e.InvitationId!.Value, e => e);

        var items = invitations.Select(invitation =>
        {
            employeesByInvitationId.TryGetValue(invitation.Id, out var employee);
            return new EmployerEmployeeListItemResponse
            {
                EmployeeId = employee?.Id,
                InvitationId = invitation.Id,
                EmployeeName = employee == null ? invitation.EmployeeName : $"{employee.FirstName} {employee.LastName}".Trim(),
                EmailAddress = employee?.WorkEmail ?? invitation.EmployeeEmail,
                Department = employee?.Department ?? invitation.Department,
                EmploymentType = employee?.EmploymentType ?? invitation.EmploymentType,
                JobTitle = employee?.JobTitle ?? invitation.JobTitle,
                InvitationStatus = invitation.Status,
                AccountStatus = employee?.Status,
                HraBalance = employee?.HraBalance ?? 0,
                ClaimsCount = employee != null && claimCounts.TryGetValue(employee.Id, out var count) ? count : 0,
                DateInvited = invitation.SentAt,
                StartDate = employee?.WorkStartDate ?? invitation.StartDate
            };
        }).ToList();

        foreach (var legacyEmployee in employees.Where(e => !e.InvitationId.HasValue))
        {
            items.Add(new EmployerEmployeeListItemResponse
            {
                EmployeeId = legacyEmployee.Id,
                InvitationId = Guid.Empty,
                EmployeeName = $"{legacyEmployee.FirstName} {legacyEmployee.LastName}".Trim(),
                EmailAddress = !string.IsNullOrWhiteSpace(legacyEmployee.WorkEmail) ? legacyEmployee.WorkEmail : legacyEmployee.Email,
                Department = legacyEmployee.Department,
                EmploymentType = legacyEmployee.EmploymentType,
                JobTitle = legacyEmployee.JobTitle,
                InvitationStatus = InvitationStatus.Accepted,
                AccountStatus = legacyEmployee.Status,
                HraBalance = legacyEmployee.HraBalance,
                ClaimsCount = claimCounts.TryGetValue(legacyEmployee.Id, out var count) ? count : 0,
                DateInvited = legacyEmployee.CreatedAt,
                StartDate = legacyEmployee.WorkStartDate
            });
        }

        IEnumerable<EmployerEmployeeListItemResponse> filtered = items;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            filtered = filtered.Where(i =>
                i.EmployeeName.ToLower().Contains(term) ||
                i.EmailAddress.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(invitationStatus) && Enum.TryParse<InvitationStatus>(invitationStatus, true, out var parsedInvitationStatus))
        {
            filtered = filtered.Where(i => i.InvitationStatus == parsedInvitationStatus);
        }

        if (!string.IsNullOrWhiteSpace(department))
        {
            filtered = filtered.Where(i => string.Equals(i.Department, department, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(employmentType) && Enum.TryParse<EmploymentType>(employmentType, true, out var parsedEmploymentType))
        {
            filtered = filtered.Where(i => i.EmploymentType == parsedEmploymentType);
        }

        var filteredList = filtered
            .OrderByDescending(i => i.DateInvited)
            .ToList();

        return new EmployerEmployeeListResponse
        {
            TotalEmployeesInvited = items.Count,
            ActiveEmployees = items.Count(i => i.AccountStatus == EmployeeAccountStatus.Active),
            PendingInvitations = items.Count(i => i.InvitationStatus == InvitationStatus.Pending),
            ExpiredInvitations = items.Count(i => i.InvitationStatus == InvitationStatus.Expired),
            Employees = filteredList
        };
    }

    public async Task<EmployerEmployeeDetailResponse> GetEmployeeAsync(Guid employerId, Guid employeeId)
    {
        var employee = await _db.Employees
            .Include(e => e.Invitation)
            .FirstOrDefaultAsync(e => e.Id == employeeId && e.EmployerId == employerId)
            ?? throw new InvalidOperationException("Employee not found.");

        var claimsCount = await _db.Claims.CountAsync(c => c.EmployeeId == employeeId);
        var invitation = employee.Invitation;

        return new EmployerEmployeeDetailResponse
        {
            EmployeeId = employee.Id,
            InvitationId = employee.InvitationId,
            FullName = $"{employee.FirstName} {employee.LastName}".Trim(),
            WorkEmail = !string.IsNullOrWhiteSpace(employee.WorkEmail) ? employee.WorkEmail : invitation?.EmployeeEmail ?? string.Empty,
            PersonalEmail = employee.PersonalEmail,
            Department = employee.Department,
            EmploymentType = employee.EmploymentType,
            JobTitle = employee.JobTitle,
            WorkStartDate = employee.WorkStartDate,
            Status = employee.Status,
            HraBalance = employee.HraBalance,
            ClaimsCount = claimsCount,
            OnboardedAt = employee.OnboardedAt,
            DateInvited = invitation?.SentAt ?? employee.CreatedAt,
            InvitationStatus = invitation?.Status ?? InvitationStatus.Accepted
        };
    }

    public async Task<EmployerEmployeeDetailResponse> UpdateEmployeeAsync(Guid employerId, Guid employeeId, UpdateEmployerEmployeeRequest request)
    {
        var employee = await _db.Employees
            .Include(e => e.Invitation)
            .FirstOrDefaultAsync(e => e.Id == employeeId && e.EmployerId == employerId)
            ?? throw new InvalidOperationException("Employee not found.");

        employee.Department = request.Department.Trim();
        employee.EmploymentType = request.EmploymentType;
        employee.JobTitle = request.JobTitle.Trim();
        employee.WorkStartDate = request.WorkStartDate;

        if (employee.Invitation != null)
        {
            employee.Invitation.Department = employee.Department;
            employee.Invitation.EmploymentType = employee.EmploymentType;
            employee.Invitation.JobTitle = employee.JobTitle;
            employee.Invitation.StartDate = request.WorkStartDate ?? employee.Invitation.StartDate;
            employee.Invitation.HraPlanTier = request.HraPlanTier.Trim();
        }

        await _db.SaveChangesAsync();
        return await GetEmployeeAsync(employerId, employeeId);
    }

    public async Task DeactivateEmployeeAsync(Guid employerId, Guid employeeId, string actorUserId)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == employeeId && e.EmployerId == employerId)
            ?? throw new InvalidOperationException("Employee not found.");

        employee.Status = EmployeeAccountStatus.Inactive;
        employee.IsActive = false;

        if (!string.IsNullOrWhiteSpace(employee.UserId))
        {
            var user = await _userManager.FindByIdAsync(employee.UserId);
            if (user != null)
            {
                user.IsActive = false;
                await _userManager.UpdateAsync(user);
            }
        }

        await AddAuditLogAsync(actorUserId, "Deactivate", "Employee", employee.Id.ToString(), employee.WorkEmail);
        await _db.SaveChangesAsync();
    }

    public async Task ReactivateEmployeeAsync(Guid employerId, Guid employeeId, string actorUserId)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == employeeId && e.EmployerId == employerId)
            ?? throw new InvalidOperationException("Employee not found.");

        employee.Status = EmployeeAccountStatus.Active;
        employee.IsActive = true;

        if (!string.IsNullOrWhiteSpace(employee.UserId))
        {
            var user = await _userManager.FindByIdAsync(employee.UserId);
            if (user != null)
            {
                user.IsActive = true;
                await _userManager.UpdateAsync(user);
            }
        }

        await AddAuditLogAsync(actorUserId, "Reactivate", "Employee", employee.Id.ToString(), employee.WorkEmail);
        await _db.SaveChangesAsync();
    }

    private async Task SyncInvitationStatusesAsync(Guid employerId)
    {
        var invitations = await _db.Invitations
            .Where(i => i.EmployerId == employerId && i.Status == InvitationStatus.Pending && i.TokenExpiresAt <= DateTime.UtcNow)
            .ToListAsync();

        if (invitations.Count == 0)
        {
            return;
        }

        foreach (var invitation in invitations)
        {
            invitation.Status = InvitationStatus.Expired;
        }

        await _db.SaveChangesAsync();

        foreach (var invitation in invitations)
        {
            await NotifyInvitationExpiredAsync(invitation);
        }
    }

    private async Task<Invitation> GetEmployerInvitationAsync(Guid employerId, Guid invitationId)
    {
        return await _db.Invitations.FirstOrDefaultAsync(i => i.Id == invitationId && i.EmployerId == employerId)
            ?? throw new InvalidOperationException("Invitation not found.");
    }

    private Task SendInvitationEmailAsync(Invitation invitation, string employerName, bool resent)
    {
        var setupUrl = BuildInvitationUrl(invitation.Token);
        var subject = resent
            ? "Your HRA Benefits invitation has been resent"
            : $"You are invited to {employerName} HRA Benefits Platform";

        var body = resent
            ? $"""
                <h2 style='color:#2563eb;'>Your HRA Benefits invitation has been resent</h2>
                <p>Hi {invitation.EmployeeName},</p>
                <p>{employerName} has resent your invitation to join the HRA Benefits Platform.</p>
                <p>Your previous link has been cancelled.</p>
                <p><a href='{setupUrl}' style='padding:12px 24px;background:#2563eb;color:#fff;text-decoration:none;border-radius:8px;display:inline-block;'>Set Up My Account</a></p>
                <p>This invitation expires in 7 days.</p>
                """
            : $"""
                <h2 style='color:#2563eb;'>You are invited to {employerName} HRA Benefits Platform</h2>
                <p>Hi {invitation.EmployeeName},</p>
                <p>{employerName} has set up Health Reimbursement Arrangement benefits for you.</p>
                <p>Your employer will reimburse your healthcare expenses through this platform.</p>
                <p><a href='{setupUrl}' style='padding:12px 24px;background:#2563eb;color:#fff;text-decoration:none;border-radius:8px;display:inline-block;'>Set Up My Account</a></p>
                <p>This invitation expires in 7 days. If you did not expect this email please ignore it.</p>
                """;

        _ = _emailService.SendEmailAsync(invitation.EmployeeEmail, subject, body);
        return Task.CompletedTask;
    }

    private async Task NotifyInvitationExpiredAsync(Invitation invitation)
    {
        var adminEmails = await _db.Users
            .Where(u => u.EmployerId == invitation.EmployerId && u.Role == "EmployerAdmin" && !string.IsNullOrWhiteSpace(u.Email))
            .Select(u => u.Email!)
            .Distinct()
            .ToListAsync();

        if (adminEmails.Count == 0)
        {
            return;
        }

        var body = $"""
            <h2 style='color:#dc2626;'>Invitation expired for {invitation.EmployeeName}</h2>
            <p>The invitation sent to {invitation.EmployeeName} expired without being accepted.</p>
            <p><a href='{BuildEmployerInvitationsUrl()}' style='padding:12px 24px;background:#2563eb;color:#fff;text-decoration:none;border-radius:8px;display:inline-block;'>Resend Invitation</a></p>
            """;

        foreach (var email in adminEmails)
        {
            _ = _emailService.SendEmailAsync(email, $"Invitation expired for {invitation.EmployeeName}", body);
        }
    }

    private async Task AddAuditLogAsync(string userId, string action, string entityType, string entityId, string marker)
    {
        var user = await _userManager.FindByIdAsync(userId);
        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            UserEmail = user?.Email ?? marker,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            NewValues = marker,
            IpAddress = string.Empty,
            UserAgent = string.Empty,
            Timestamp = DateTime.UtcNow
        });
    }

    private InvitationListItemResponse MapInvitation(Invitation invitation)
    {
        return new InvitationListItemResponse
        {
            Id = invitation.Id,
            EmployeeName = invitation.EmployeeName,
            EmployeeEmail = invitation.EmployeeEmail,
            Department = invitation.Department,
            EmploymentType = invitation.EmploymentType,
            JobTitle = invitation.JobTitle,
            StartDate = invitation.StartDate,
            HraPlanTier = invitation.HraPlanTier,
            Status = invitation.Status,
            SentAt = invitation.SentAt,
            TokenExpiresAt = invitation.TokenExpiresAt,
            DaysUntilExpiry = Math.Max(0, (int)Math.Ceiling((invitation.TokenExpiresAt - DateTime.UtcNow).TotalDays)),
            AcceptedAt = invitation.AcceptedAt,
            ResentAt = invitation.ResentAt,
            ResentCount = invitation.ResentCount
        };
    }

    private string BuildInvitationUrl(string token)
    {
        var frontendUrl = _configuration["Frontend:Url"] ?? "http://localhost:4200";
        return $"{frontendUrl}/invite/accept/{token}";
    }

    private string BuildEmployerInvitationsUrl()
    {
        var frontendUrl = _configuration["Frontend:Url"] ?? "http://localhost:4200";
        return $"{frontendUrl}/employer/employees/invitations";
    }

    private static string GenerateToken()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    }
}
