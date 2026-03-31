using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRA.Application.DTOs;
using HRA.Domain.Entities;
using HRA.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HRA.Infrastructure.Services;

/// <summary>
/// Pulls real database context per role for injection into Gemini system prompts.
/// </summary>
public class ChatbotContextService
{
    private readonly HraDbContext _db;

    public ChatbotContextService(HraDbContext db)
    {
        _db = db;
    }

    public async Task<ChatbotContextDto> GetContextAsync(string userId, string role)
    {
        return role switch
        {
            "Employee" => await GetEmployeeContext(userId),
            "EmployerAdmin" => await GetEmployerAdminContext(userId),
            "SystemAdmin" => GetSystemAdminContext(),
            "ClinicAdmin" => await GetClinicAdminContext(userId),
            _ => new ChatbotContextDto { Role = role, PanelTitle = "Assistant", PanelSubtitle = "How can I help?" }
        };
    }

    public async Task<string> BuildSystemPrompt(string userId, string role)
    {
        var ctx = await GetContextAsync(userId, role);
        return role switch
        {
            "Employee" => BuildEmployeePrompt(ctx),
            "EmployerAdmin" => BuildEmployerPrompt(ctx),
            "SystemAdmin" => BuildSystemAdminPrompt(ctx),
            "ClinicAdmin" => BuildClinicPrompt(ctx),
            _ => "You are a helpful assistant for the HRA platform."
        };
    }

    private IQueryable<Employee> EmployeeContextQuery()
    {
        return _db.Employees
            .Include(e => e.Employer)
            .Include(e => e.HraPlan);
    }

    private async Task<Employee?> ResolveEmployeeAsync(string userId)
    {
        var employee = await EmployeeContextQuery()
            .FirstOrDefaultAsync(e => e.UserId == userId);

        if (employee != null)
        {
            return employee;
        }

        var user = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.Id, u.EmployeeId, u.Email })
            .FirstOrDefaultAsync();

        if (user == null)
        {
            return null;
        }

        if (user.EmployeeId.HasValue)
        {
            employee = await EmployeeContextQuery()
                .FirstOrDefaultAsync(e => e.Id == user.EmployeeId.Value);
        }

        if (employee == null && !string.IsNullOrWhiteSpace(user.Email))
        {
            employee = await EmployeeContextQuery()
                .FirstOrDefaultAsync(e => e.Email == user.Email);
        }

        if (employee != null && employee.UserId != userId)
        {
            employee.UserId = userId;
            await _db.SaveChangesAsync();
        }

        return employee;
    }

    private async Task<ChatbotContextDto> GetEmployeeContext(string userId)
    {
        var employee = await ResolveEmployeeAsync(userId);
        var data = new Dictionary<string, object?>();

        if (employee != null)
        {
            var balance = await _db.HraBalances
                .Where(b => b.EmployeeId == employee.Id)
                .OrderByDescending(b => b.PlanYear)
                .FirstOrDefaultAsync();

            var annualLimit = balance?.AnnualLimit
                ?? (employee.HasDependents
                    ? employee.HraPlan?.AnnualCapFamily
                    : employee.HraPlan?.AnnualCapSingle)
                ?? 0;

            var totalCount = await _db.Claims.CountAsync(c => c.EmployeeId == employee.Id);
            var pendingCount = await _db.Claims.CountAsync(c => c.EmployeeId == employee.Id && c.Status == Domain.Enums.ClaimStatus.Submitted);
            var approvedCount = await _db.Claims.CountAsync(c => c.EmployeeId == employee.Id && c.Status == Domain.Enums.ClaimStatus.Approved);
            var totalReimbursed = await _db.Claims
                .Where(c => c.EmployeeId == employee.Id && c.PaidAmount > 0)
                .SumAsync(c => c.PaidAmount);

            data["employeeName"] = $"{employee.FirstName} {employee.LastName}";
            data["annualLimit"] = annualLimit;
            data["amountUsed"] = balance?.AmountUsed ?? 0;
            data["availableBalance"] = employee.HraBalance;
            data["planType"] = employee.HraPlan?.PlanType.ToString() ?? "N/A";
            data["planStart"] = employee.HraPlan?.PlanStartDate.ToString("yyyy-MM-dd") ?? "N/A";
            data["planEnd"] = employee.HraPlan?.PlanEndDate.ToString("yyyy-MM-dd") ?? "N/A";
            data["totalClaims"] = totalCount;
            data["pendingClaims"] = pendingCount;
            data["approvedThisYear"] = approvedCount;
            data["totalReimbursed"] = totalReimbursed;
            data["bankLinked"] = false;
        }

        return new ChatbotContextDto
        {
            Role = "Employee",
            PanelTitle = "HRA Assistant",
            PanelSubtitle = "Your benefits helper",
            Data = data
        };
    }

    private async Task<ChatbotContextDto> GetEmployerAdminContext(string userId)
    {
        var data = new Dictionary<string, object?>();

        var employerId = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.EmployerId)
            .FirstOrDefaultAsync();

        if (!employerId.HasValue || employerId == Guid.Empty)
        {
            employerId = (await ResolveEmployeeAsync(userId))?.EmployerId;
        }

        var employer = employerId.HasValue && employerId != Guid.Empty
            ? await _db.Employers
                .Include(e => e.HraPlans)
                .Include(e => e.Employees)
                .FirstOrDefaultAsync(e => e.Id == employerId.Value)
            : null;

        if (employer != null)
        {
            var plan = employer.HraPlans.FirstOrDefault(p => p.IsActive);
            var employeeIds = employer.Employees.Select(e => e.Id).ToList();
            var thisMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            var claimsThisMonth = await _db.Claims.CountAsync(c => employeeIds.Contains(c.EmployeeId) && c.SubmittedAt >= thisMonth);
            var approvedThisMonth = await _db.Claims.CountAsync(c => employeeIds.Contains(c.EmployeeId) && c.Status == Domain.Enums.ClaimStatus.Approved && c.ReviewedAt >= thisMonth);
            var pendingClaims = await _db.Claims.CountAsync(c => employeeIds.Contains(c.EmployeeId) && c.Status == Domain.Enums.ClaimStatus.Submitted);

            data["companyName"] = employer.CompanyName;
            data["planType"] = plan?.PlanType.ToString() ?? "N/A";
            data["totalEmployees"] = employer.Employees.Count;
            data["pendingClaims"] = pendingClaims;
            data["claimsThisMonth"] = claimsThisMonth;
            data["approvedThisMonth"] = approvedThisMonth;
            data["planStart"] = plan?.PlanStartDate.ToString("yyyy-MM-dd") ?? "N/A";
            data["planEnd"] = plan?.PlanEndDate.ToString("yyyy-MM-dd") ?? "N/A";
            data["annualLimit"] = plan?.AnnualCapSingle ?? 0;
        }

        return new ChatbotContextDto
        {
            Role = "EmployerAdmin",
            PanelTitle = "HR Assistant",
            PanelSubtitle = "Manage your HRA plan",
            Data = data
        };
    }

    private ChatbotContextDto GetSystemAdminContext()
    {
        var today = DateTime.UtcNow.Date;
        var data = new Dictionary<string, object?>
        {
            ["totalEmployers"] = _db.Employers.Count(),
            ["totalEmployees"] = _db.Employees.Count(),
            ["claimsToday"] = _db.Claims.Count(c => c.SubmittedAt != null && c.SubmittedAt.Value.Date == today),
            ["autoApprovedToday"] = _db.Claims.Count(c => c.Status == Domain.Enums.ClaimStatus.Approved && c.ReviewedAt != null && c.ReviewedAt.Value.Date == today),
            ["fraudFlagsToday"] = _db.Claims.Count(c => c.IsFraudFlagged && c.CreatedAt.Date == today),
            ["fraudPending"] = _db.Claims.Count(c => c.IsFraudFlagged && c.Status == Domain.Enums.ClaimStatus.Submitted)
        };

        return new ChatbotContextDto
        {
            Role = "SystemAdmin",
            PanelTitle = "Ops Assistant",
            PanelSubtitle = "Platform operations",
            Data = data
        };
    }

    private async Task<ChatbotContextDto> GetClinicAdminContext(string userId)
    {
        var data = new Dictionary<string, object?>();
        var thisMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var today = DateTime.UtcNow.Date;

        var appointmentsToday = await _db.Appointments.CountAsync(a => a.StartTimeUtc.Date == today);
        var claimsThisMonth = await _db.Claims.CountAsync(c => c.SubmittedAt >= thisMonth);

        data["appointmentsToday"] = appointmentsToday;
        data["billsThisMonth"] = claimsThisMonth;

        return new ChatbotContextDto
        {
            Role = "ClinicAdmin",
            PanelTitle = "Clinic Assistant",
            PanelSubtitle = "Billing and payments",
            Data = data
        };
    }

    private static string BuildEmployeePrompt(ChatbotContextDto ctx)
    {
        var d = ctx.Data;
        return $@"You are a friendly HRA benefits assistant helping an employee named {d.GetValueOrDefault("employeeName", "there")} understand and use their Health Reimbursement Arrangement benefits.

Their current HRA data:
Annual Limit: ${d.GetValueOrDefault("annualLimit", 0)}
Amount Used: ${d.GetValueOrDefault("amountUsed", 0)}
Available Balance: ${d.GetValueOrDefault("availableBalance", 0)}
Plan Type: {d.GetValueOrDefault("planType", "N/A")}
Plan Year: {d.GetValueOrDefault("planStart", "N/A")} to {d.GetValueOrDefault("planEnd", "N/A")}
Total Claims: {d.GetValueOrDefault("totalClaims", 0)}
Pending Claims: {d.GetValueOrDefault("pendingClaims", 0)}
Approved This Year: {d.GetValueOrDefault("approvedThisYear", 0)}
Total Reimbursed: ${d.GetValueOrDefault("totalReimbursed", 0)}

Rules:
- Always use real numbers from the data above.
- Never give tax, legal, or medical advice.
- Keep answers under 4 sentences.
- Be friendly, warm, and encouraging.
- Guide to the correct platform page when relevant.
- If unsure, suggest contacting the HR department.";
    }

    private static string BuildEmployerPrompt(ChatbotContextDto ctx)
    {
        var d = ctx.Data;
        return $@"You are a professional HR management assistant helping an employer admin at {d.GetValueOrDefault("companyName", "the company")} manage their Health Reimbursement Arrangement plan.

Current HRA plan data:
Plan Type: {d.GetValueOrDefault("planType", "N/A")}
Total Employees: {d.GetValueOrDefault("totalEmployees", 0)}
Pending Claims: {d.GetValueOrDefault("pendingClaims", 0)}
Claims This Month: {d.GetValueOrDefault("claimsThisMonth", 0)}
Approved This Month: {d.GetValueOrDefault("approvedThisMonth", 0)}
Plan Year: {d.GetValueOrDefault("planStart", "N/A")} to {d.GetValueOrDefault("planEnd", "N/A")}
Per Employee Limit: ${d.GetValueOrDefault("annualLimit", 0)}

Rules:
- Always use real numbers from the data above.
- Be professional and efficient in tone.
- Help the employer manage their HRA program.
- Never make claim approval decisions for them.
- Never give legal advice about employees.
- Keep answers concise and actionable.
- Guide to the correct platform page when relevant.";
    }

    private static string BuildSystemAdminPrompt(ChatbotContextDto ctx)
    {
        var d = ctx.Data;
        return $@"You are an operations assistant helping a system administrator manage the HRA platform infrastructure and operations.

Current platform metrics:
Total Employers: {d.GetValueOrDefault("totalEmployers", 0)}
Total Employees: {d.GetValueOrDefault("totalEmployees", 0)}
Claims Today: {d.GetValueOrDefault("claimsToday", 0)}
Auto Approved Today: {d.GetValueOrDefault("autoApprovedToday", 0)}
Fraud Flags Today: {d.GetValueOrDefault("fraudFlagsToday", 0)}
Fraud Pending Review: {d.GetValueOrDefault("fraudPending", 0)}

Rules:
- Always use real metrics from the data above.
- Be direct, technical, and efficient.
- Focus on operational insights and actions.
- Never expose individual employee PHI.
- Never access specific claim content.
- Help the admin monitor and manage the platform.
- Flag anything that looks like a P0 issue.
- Keep answers brief and actionable.";
    }

    private static string BuildClinicPrompt(ChatbotContextDto ctx)
    {
        var d = ctx.Data;
        return $@"You are a helpful billing assistant for a clinic, helping clinic staff manage HRA billing and payments on the platform.

Current clinic data:
Appointments Today: {d.GetValueOrDefault("appointmentsToday", 0)}
Bills This Month: {d.GetValueOrDefault("billsThisMonth", 0)}

Rules:
- Always use real numbers from the data above.
- Be professional and helpful in tone.
- Focus on billing, payments, and appointments.
- Never discuss patient medical details.
- Never give medical or legal advice.
- Keep answers under 4 sentences.
- Guide to the correct platform page when relevant.";
    }
}
