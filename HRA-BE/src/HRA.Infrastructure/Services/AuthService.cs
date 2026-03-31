using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using HRA.Application.DTOs.Auth;
using HRA.Application.Interfaces;
using HRA.Domain.Entities;
using HRA.Domain.Enums;
using HRA.Domain.Interfaces;
using HRA.Infrastructure.Data;
using HRA.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace HRA.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IConfiguration _configuration;
    private readonly IRepository<Employee> _employeeRepo;
    private readonly IRepository<Employer> _employerRepo;
    private readonly HraDbContext _db;
    private readonly HRA.Application.Common.Interfaces.IEmailService _emailService;
    private readonly INotificationService _notificationService;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        IRepository<Employee> employeeRepo,
        IRepository<Employer> employerRepo,
        HraDbContext db,
        HRA.Application.Common.Interfaces.IEmailService emailService,
        INotificationService notificationService)
    {
        _userManager = userManager;
        _configuration = configuration;
        _employeeRepo = employeeRepo;
        _employerRepo = employerRepo;
        _db = db;
        _emailService = emailService;
        _notificationService = notificationService;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        if (request.Role.Equals("Employee", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Employees must be invited by their employer before setting up an account.");
        }

        var existingUser = await _userManager.FindByEmailAsync(request.Email);
        if (existingUser != null)
        {
            throw new InvalidOperationException("User with this email already exists.");
        }

        Guid? safeEmployerId = request.EmployerId;
        if (request.Role.Equals("EmployerAdmin", StringComparison.OrdinalIgnoreCase))
        {
            safeEmployerId = await CreatePlaceholderEmployerAsync(request.FirstName, request.LastName, request.Email);
        }
        else if (safeEmployerId == null || safeEmployerId == Guid.Empty)
        {
            safeEmployerId = null;
        }

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Role = request.Role,
            EmployerId = safeEmployerId,
            IsActive = false
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"Registration failed: {string.Join(", ", result.Errors.Select(e => e.Description))}");
        }

        await _userManager.AddToRoleAsync(user, request.Role);
        await SendVerificationEmailAsync(user, "Verify your HRA Platform account");

        return new AuthResponse
        {
            UserId = user.Id,
            Email = user.Email ?? string.Empty,
            Role = user.Role,
            EmployerId = user.EmployerId,
            FullName = $"{user.FirstName} {user.LastName}".Trim(),
            RequiresEmailVerification = true
        };
    }

    public async Task<AuthResponse> RegisterEmployerAsync(RegisterEmployerRequest request)
    {
        if (await _userManager.FindByEmailAsync(request.AdminEmail) != null)
        {
            throw new InvalidOperationException("User with this email already exists.");
        }

        var employerExists = await _employerRepo.ExistsAsync(e => e.EIN == request.EIN);
        if (employerExists)
        {
            throw new InvalidOperationException("An employer with this EIN already exists.");
        }

        var (firstName, lastName) = SplitName(request.AdminFullName);

        var employer = new Employer
        {
            Id = Guid.NewGuid(),
            CompanyName = request.CompanyName,
            EIN = request.EIN,
            Address = request.Address,
            City = request.City,
            State = request.State,
            ZipCode = request.ZipCode,
            Phone = request.PhoneNumber,
            ContactEmail = request.AdminEmail,
            ContactName = request.AdminFullName,
            FullTimeEmployeeCount = 0,
            IsALE = false
        };
        await _employerRepo.AddAsync(employer);

        // Auto-create a default HRA plan so onboarded employees get a non-zero balance
        _db.HraPlans.Add(new HraPlan
        {
            Id = Guid.NewGuid(),
            PlanName = "Standard ICHRA 2026",
            PlanType = HraPlanType.ICHRA,
            PlanDescription = "Default Individual Coverage HRA plan created at employer registration.",
            MonthlyContributionSingle = 400,
            MonthlyContributionFamily = 800,
            AnnualCapSingle = 4800,
            AnnualCapFamily = 9600,
            PlanStartDate = new DateTime(DateTime.UtcNow.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            PlanEndDate = new DateTime(DateTime.UtcNow.Year, 12, 31, 23, 59, 59, DateTimeKind.Utc),
            EligibleExpenseCategories = "[\"DoctorVisit\", \"DentalCare\", \"VisionCare\", \"Prescription\", \"MentalHealth\", \"OtherQualified\"]",
            IsActive = true,
            EmployerId = employer.Id
        });
        await _db.SaveChangesAsync();

        var user = new ApplicationUser
        {
            UserName = request.AdminEmail,
            Email = request.AdminEmail,
            FirstName = firstName,
            LastName = lastName,
            Role = "EmployerAdmin",
            EmployerId = employer.Id,
            IsActive = false
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"Registration failed: {string.Join(", ", result.Errors.Select(e => e.Description))}");
        }

        await _userManager.AddToRoleAsync(user, "EmployerAdmin");
        await SendVerificationEmailAsync(user, "Verify your HRA Platform account");

        return new AuthResponse
        {
            UserId = user.Id,
            Email = user.Email ?? string.Empty,
            Role = user.Role,
            EmployerId = user.EmployerId,
            FullName = $"{user.FirstName} {user.LastName}".Trim(),
            RequiresEmailVerification = true
        };
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null || !await _userManager.CheckPasswordAsync(user, request.Password))
        {
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        if (!user.IsActive)
        {
            if (!user.EmailConfirmed)
            {
                await SendVerificationEmailAsync(user, "Verify your HRA Platform account");
                return new AuthResponse
                {
                    RequiresEmailVerification = true,
                    UserId = user.Id,
                    Email = user.Email ?? string.Empty,
                    Role = user.Role,
                    EmployerId = user.EmployerId,
                    EmployeeId = user.EmployeeId,
                    InvitationId = user.InvitationId
                };
            }

            throw new UnauthorizedAccessException("Account is deactivated.");
        }

        if (!user.EmailConfirmed)
        {
            await SendVerificationEmailAsync(user, "Verify your HRA Platform account");
            return new AuthResponse
            {
                RequiresEmailVerification = true,
                UserId = user.Id,
                Email = user.Email ?? string.Empty,
                Role = user.Role,
                EmployerId = user.EmployerId,
                EmployeeId = user.EmployeeId,
                InvitationId = user.InvitationId
            };
        }

        if (user.Role == "Employee" && user.EmployeeId == null)
        {
            var newEmployeeId = Guid.NewGuid();
            user.EmployeeId = newEmployeeId;

            await _employeeRepo.AddAsync(new Employee
            {
                Id = newEmployeeId,
                UserId = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email!,
                PersonalEmail = user.Email!,
                WorkEmail = user.Email!,
                HireDate = DateTime.UtcNow,
                HraBalance = 5000,
                IsActive = true,
                Status = EmployeeAccountStatus.Active,
                EmployerId = user.EmployerId ?? await EnsureSandboxEmployerAsync(),
                OnboardedAt = DateTime.UtcNow
            });
        }

        user.LastLoginAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        return await GenerateAuthResponse(user);
    }

    public async Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request)
    {
        var principal = GetPrincipalFromExpiredToken(request.Token);
        var userId = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId == null)
        {
            throw new UnauthorizedAccessException("Invalid token.");
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null || user.RefreshToken != request.RefreshToken || user.RefreshTokenExpiryTime <= DateTime.UtcNow)
        {
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");
        }

        return await GenerateAuthResponse(user);
    }

    public async Task<AuthResponse> VerifyEmailAsync(VerifyEmailRequest request)
    {
        return await VerifyEmailInternalAsync(request.UserId, request.Token);
    }

    public async Task<AuthResponse> VerifyEmailByRouteAsync(string userId, string token)
    {
        return await VerifyEmailInternalAsync(userId, token);
    }

    public async Task<InvitationValidationResponse> ValidateInvitationAsync(string token)
    {
        var invitation = await GetInvitationForAcceptanceAsync(token);
        var employer = await _db.Employers.FirstAsync(e => e.Id == invitation.EmployerId);

        return new InvitationValidationResponse
        {
            EmployeeName = invitation.EmployeeName,
            EmployerName = employer.CompanyName,
            WorkEmail = invitation.EmployeeEmail,
            Department = invitation.Department,
            EmploymentType = invitation.EmploymentType,
            JobTitle = invitation.JobTitle,
            StartDate = invitation.StartDate,
            HraPlanTier = invitation.HraPlanTier,
            TokenExpiresAt = invitation.TokenExpiresAt
        };
    }

    public async Task<AuthResponse> AcceptInvitationAsync(string token, AcceptInvitationRequest request)
    {
        var invitation = await GetInvitationForAcceptanceAsync(token);

        if (request.Password != request.ConfirmPassword)
        {
            throw new InvalidOperationException("Password and confirm password do not match.");
        }

        var personalEmail = request.PersonalEmail.Trim();
        if (string.IsNullOrWhiteSpace(personalEmail))
        {
            throw new InvalidOperationException("Personal email is required.");
        }

        if (await _userManager.FindByEmailAsync(personalEmail) != null)
        {
            throw new InvalidOperationException("An account already exists with this email address.");
        }

        var (firstName, lastName) = SplitName(invitation.EmployeeName);
        var activePlan = await _db.HraPlans
            .Where(p => p.EmployerId == invitation.EmployerId && p.IsActive)
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefaultAsync();

        var employee = new Employee
        {
            Id = Guid.NewGuid(),
            FirstName = firstName,
            LastName = lastName,
            Email = personalEmail,
            PersonalEmail = personalEmail,
            WorkEmail = invitation.EmployeeEmail,
            Phone = request.PhoneNumber,
            DateOfBirth = DateTime.SpecifyKind(request.DateOfBirth, DateTimeKind.Utc),
            Address = request.HomeAddress,
            City = request.City,
            State = request.StateOfResidence,
            ZipCode = request.ZipCode,
            HireDate = invitation.StartDate,
            WorkStartDate = invitation.StartDate,
            EmployerId = invitation.EmployerId,
            HraPlanId = activePlan?.Id,
            HraBalance = activePlan?.AnnualCapSingle ?? 4800,
            InvitationId = invitation.Id,
            InvitedBy = invitation.InvitedByUserId,
            OnboardedAt = DateTime.UtcNow,
            EmploymentType = invitation.EmploymentType,
            Department = invitation.Department,
            JobTitle = invitation.JobTitle,
            Status = EmployeeAccountStatus.Active,
            IsActive = true
        };

        await _employeeRepo.AddAsync(employee);

        var user = new ApplicationUser
        {
            UserName = personalEmail,
            Email = personalEmail,
            FirstName = firstName,
            LastName = lastName,
            Role = "Employee",
            EmployerId = invitation.EmployerId,
            EmployeeId = employee.Id,
            InvitationId = invitation.Id,
            EmailConfirmed = true,
            IsActive = true,
            LastLoginAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            throw new InvalidOperationException($"Unable to create employee account: {string.Join(", ", createResult.Errors.Select(e => e.Description))}");
        }

        await _userManager.AddToRoleAsync(user, "Employee");

        employee.UserId = user.Id;
        await _employeeRepo.UpdateAsync(employee);

        invitation.Status = InvitationStatus.Accepted;
        invitation.AcceptedAt = DateTime.UtcNow;
        invitation.Token = $"used-{Guid.NewGuid():N}";
        await _db.SaveChangesAsync();

        await EnsureInitialBalanceAsync(employee, activePlan);
        await NotifyEmployerEmployeeActivatedAsync(invitation, employee);

        // Notify the employee themselves via in-app notification
        _ = _notificationService.CreateAsync(user.Id, "Welcome to HRA", "Your account has been set up successfully. Complete your ACA coverage setup before submitting claims.", "Welcome", "/employee/enrollment");

        return await GenerateAuthResponse(user);
    }

    public async Task RevokeTokenAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            throw new InvalidOperationException("User not found.");
        }

        user.RefreshToken = null;
        user.RefreshTokenExpiryTime = null;
        await _userManager.UpdateAsync(user);
    }

    private async Task<AuthResponse> VerifyEmailInternalAsync(string userId, string token)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            throw new InvalidOperationException("User not found.");
        }

        var decodedTokenBytes = WebEncoders.Base64UrlDecode(token);
        var decodedToken = Encoding.UTF8.GetString(decodedTokenBytes);

        var result = await _userManager.ConfirmEmailAsync(user, decodedToken);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException("Email verification failed. The secure token may be invalid, mangled, or expired.");
        }

        user.IsActive = true;
        user.LastLoginAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        return await GenerateAuthResponse(user);
    }

    private async Task<AuthResponse> GenerateAuthResponse(ApplicationUser user)
    {
        var token = GenerateJwtToken(user);
        var refreshToken = GenerateRefreshToken();

        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);
        await _userManager.UpdateAsync(user);

        return new AuthResponse
        {
            Token = token,
            RefreshToken = refreshToken,
            Expiration = DateTime.UtcNow.AddHours(1),
            UserId = user.Id,
            Email = user.Email!,
            Role = user.Role,
            FullName = $"{user.FirstName} {user.LastName}".Trim(),
            EmployerId = user.EmployerId,
            EmployeeId = user.EmployeeId,
            InvitationId = user.InvitationId
        };
    }

    private string GenerateJwtToken(ApplicationUser user)
    {
        var jwtKey = _configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key not configured");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<System.Security.Claims.Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Email, user.Email!),
            new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}".Trim()),
            new(ClaimTypes.Role, user.Role),
            new("employerId", user.EmployerId?.ToString() ?? string.Empty),
            new("employeeId", user.EmployeeId?.ToString() ?? string.Empty),
            new("invitationId", user.InvitationId?.ToString() ?? string.Empty)
        };

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string GenerateRefreshToken()
    {
        var randomBytes = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);
        return Convert.ToBase64String(randomBytes);
    }

    private ClaimsPrincipal GetPrincipalFromExpiredToken(string token)
    {
        var jwtKey = _configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key not configured");
        var tokenValidationParameters = new TokenValidationParameters
        {
            ValidateAudience = false,
            ValidateIssuer = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = false
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var principal = tokenHandler.ValidateToken(token, tokenValidationParameters, out var securityToken);

        if (securityToken is not JwtSecurityToken jwtSecurityToken ||
            !jwtSecurityToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
        {
            throw new SecurityTokenException("Invalid token.");
        }

        return principal;
    }

    private async Task SendVerificationEmailAsync(ApplicationUser user, string subject)
    {
        var rawToken = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var token = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(rawToken));
        var verificationUrl = BuildVerificationUrl(user.Id, token);

        _ = _emailService.SendEmailAsync(
            user.Email!,
            subject,
            $"""
            <h2 style='color:#2563eb;'>Verify your HRA Platform account</h2>
            <p>Thank you for registering on the HRA Platform.</p>
            <p>Click below to verify your email address and activate your account.</p>
            <p><a href='{verificationUrl}' style='padding:12px 24px;background:#2563eb;color:#fff;text-decoration:none;border-radius:8px;display:inline-block;'>Verify Email Address</a></p>
            <p>This link expires according to your account verification policy.</p>
            """
        );
    }

    private async Task<Invitation> GetInvitationForAcceptanceAsync(string token)
    {
        await ExpireOutstandingInvitationsAsync();

        var invitation = await _db.Invitations
            .FirstOrDefaultAsync(i => i.Token == token && !i.IsDeleted);

        if (invitation == null || invitation.Status == InvitationStatus.Cancelled || invitation.Status == InvitationStatus.Accepted)
        {
            throw new InvalidOperationException("Link expired. Please ask your employer to resend the invitation.");
        }

        if (invitation.TokenExpiresAt <= DateTime.UtcNow || invitation.Status == InvitationStatus.Expired)
        {
            invitation.Status = InvitationStatus.Expired;
            await _db.SaveChangesAsync();
            throw new InvalidOperationException("Link expired. Please ask your employer to resend the invitation.");
        }

        return invitation;
    }

    private async Task ExpireOutstandingInvitationsAsync()
    {
        var expiredInvitations = await _db.Invitations
            .Where(i => i.Status == InvitationStatus.Pending && i.TokenExpiresAt <= DateTime.UtcNow)
            .ToListAsync();

        if (expiredInvitations.Count == 0)
        {
            return;
        }

        foreach (var invitation in expiredInvitations)
        {
            invitation.Status = InvitationStatus.Expired;
        }

        await _db.SaveChangesAsync();

        foreach (var invitation in expiredInvitations)
        {
            await NotifyEmployerInvitationExpiredAsync(invitation);
        }
    }

    private async Task EnsureInitialBalanceAsync(Employee employee, HraPlan? activePlan)
    {
        var existing = await _db.HraBalances.AnyAsync(b => b.EmployeeId == employee.Id && b.PlanYear == DateTime.UtcNow.Year);
        if (existing)
        {
            return;
        }

        var annualLimit = activePlan == null
            ? (employee.HraBalance > 0 ? employee.HraBalance : 4800)
            : employee.HasDependents
                ? activePlan.AnnualCapFamily
                : activePlan.AnnualCapSingle;

        _db.HraBalances.Add(new HraBalance
        {
            Id = Guid.NewGuid(),
            EmployeeId = employee.Id,
            EmployerId = employee.EmployerId,
            PlanYear = DateTime.UtcNow.Year,
            AnnualLimit = annualLimit,
            AmountUsed = 0,
            AmountPending = 0,
            AmountAvailable = employee.HraBalance,
            LastUpdated = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
    }

    private async Task NotifyEmployerEmployeeActivatedAsync(Invitation invitation, Employee employee)
    {
        var employer = await _db.Employers.FirstAsync(e => e.Id == invitation.EmployerId);
        var adminEmails = await GetEmployerAdminEmailsAsync(invitation.EmployerId);
        var body = $"""
            <h2 style='color:#16a34a;'>{employee.FirstName} {employee.LastName} has joined your HRA platform</h2>
            <p>{employee.FirstName} {employee.LastName} has completed account setup and is now active on your HRA plan.</p>
            <p>You can view their profile in your employee management dashboard.</p>
            <p><a href='{BuildEmployerEmployeesUrl()}' style='padding:12px 24px;background:#2563eb;color:#fff;text-decoration:none;border-radius:8px;display:inline-block;'>View Employee Dashboard</a></p>
            <p>{employer.CompanyName}</p>
            """;

        foreach (var email in adminEmails)
        {
            _ = _emailService.SendEmailAsync(email, $"{employee.FirstName} {employee.LastName} has joined your HRA platform", body);
        }

        // Notify employer admin via in-app
        var employerAdmins = await _db.Users
            .Where(u => u.EmployerId == invitation.EmployerId && u.Role == "EmployerAdmin")
            .ToListAsync();
            
        foreach (var admin in employerAdmins)
        {
            _ = _notificationService.CreateAsync(admin.Id, "Employee Joined", $"{employee.FirstName} {employee.LastName} has accepted the invitation and joined the platform.", "EmployeeOnboarded", "/employer/employees");
        }
    }

    private async Task NotifyEmployerInvitationExpiredAsync(Invitation invitation)
    {
        var adminEmails = await GetEmployerAdminEmailsAsync(invitation.EmployerId);
        if (adminEmails.Count == 0)
        {
            return;
        }

        var sentDate = invitation.SentAt.ToString("MMMM d yyyy");
        var body = $"""
            <h2 style='color:#dc2626;'>Invitation expired for {invitation.EmployeeName}</h2>
            <p>The HRA platform invitation sent to {invitation.EmployeeName} on {sentDate} expired without being accepted.</p>
            <p><a href='{BuildEmployerInvitationsUrl()}' style='padding:12px 24px;background:#2563eb;color:#fff;text-decoration:none;border-radius:8px;display:inline-block;'>Resend Invitation</a></p>
            """;

        foreach (var email in adminEmails)
        {
            _ = _emailService.SendEmailAsync(email, $"Invitation expired for {invitation.EmployeeName}", body);
        }
    }

    private async Task<List<string>> GetEmployerAdminEmailsAsync(Guid employerId)
    {
        return await _db.Users
            .Where(u => u.EmployerId == employerId && u.Role == "EmployerAdmin" && !string.IsNullOrWhiteSpace(u.Email))
            .Select(u => u.Email!)
            .Distinct()
            .ToListAsync();
    }

    private string BuildVerificationUrl(string userId, string token)
    {
        var frontendUrl = _configuration["Frontend:Url"] ?? "http://localhost:4200";
        return $"{frontendUrl}/auth/verify/{userId}/{token}";
    }

    private string BuildEmployerEmployeesUrl()
    {
        var frontendUrl = _configuration["Frontend:Url"] ?? "http://localhost:4200";
        return $"{frontendUrl}/employer/employees";
    }

    private string BuildEmployerInvitationsUrl()
    {
        var frontendUrl = _configuration["Frontend:Url"] ?? "http://localhost:4200";
        return $"{frontendUrl}/employer/employees/invitations";
    }

    private async Task<Guid> EnsureSandboxEmployerAsync()
    {
        var employer = (await _employerRepo.GetAllAsync()).FirstOrDefault();
        if (employer == null)
        {
            employer = new Employer
            {
                Id = Guid.NewGuid(),
                CompanyName = "Sandbox Org",
                EIN = "00-0000000",
                ContactEmail = "sandbox@hra.local",
                ContactName = "Sandbox Admin"
            };
            await _employerRepo.AddAsync(employer);
        }

        return employer.Id;
    }

    private async Task<Guid> CreatePlaceholderEmployerAsync(string firstName, string lastName, string email)
    {
        var displayName = $"{firstName} {lastName}".Trim();
        var employer = new Employer
        {
            Id = Guid.NewGuid(),
            CompanyName = string.IsNullOrWhiteSpace(displayName) ? "New Employer" : $"{displayName} Employer",
            EIN = $"TMP-{Guid.NewGuid():N}"[..16],
            ContactEmail = email,
            ContactName = string.IsNullOrWhiteSpace(displayName) ? "Employer Admin" : displayName,
            Address = string.Empty,
            City = string.Empty,
            State = string.Empty,
            ZipCode = string.Empty,
            Phone = string.Empty,
            FullTimeEmployeeCount = 0,
            IsALE = false
        };

        await _employerRepo.AddAsync(employer);
        return employer.Id;
    }

    private static (string FirstName, string LastName) SplitName(string fullName)
    {
        var cleaned = (fullName ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            return ("Employer", "Admin");
        }

        var parts = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1)
        {
            return (parts[0], string.Empty);
        }

        return (parts[0], string.Join(' ', parts.Skip(1)));
    }
}
