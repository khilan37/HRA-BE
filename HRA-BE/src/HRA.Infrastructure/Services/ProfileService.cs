using HRA.Application.DTOs.Profile;
using HRA.Application.Interfaces;
using HRA.Domain.Entities;
using HRA.Domain.Interfaces;
using HRA.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using System.Security.Cryptography;
using System.Text;
using HRA.Application.Common.Interfaces;

namespace HRA.Infrastructure.Services;

public class ProfileService : IProfileService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IRepository<Employee> _employeeRepo;
    private readonly IRepository<OtpToken> _otpRepo;
    private readonly HRA.Application.Common.Interfaces.IEmailService _emailService;
    private readonly IUnitOfWork _unitOfWork;

    public ProfileService(
        UserManager<ApplicationUser> userManager,
        IRepository<Employee> employeeRepo,
        IRepository<OtpToken> otpRepo,
        HRA.Application.Common.Interfaces.IEmailService emailService,
        IUnitOfWork unitOfWork)
    {
        _userManager = userManager;
        _employeeRepo = employeeRepo;
        _otpRepo = otpRepo;
        _emailService = emailService;
        _unitOfWork = unitOfWork;
    }

    public async Task<UserProfileResponse> GetProfileAsync(string userId, string role)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) throw new InvalidOperationException("Profile not found.");

        return new UserProfileResponse
        {
            UserId = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email!,
            Role = user.Role,
            CreatedAt = user.CreatedAt
        };
    }

    public async Task<UserProfileResponse> UpdateProfileAsync(string userId, string role, UpdateProfileRequest request)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) throw new InvalidOperationException("Profile not found.");

        user.FirstName = request.FirstName;
        user.LastName = request.LastName;

        await _userManager.UpdateAsync(user);

        if (user.Role == "Employee" && user.EmployeeId.HasValue)
        {
            var emp = await _employeeRepo.GetByIdAsync(user.EmployeeId.Value);
            if (emp != null)
            {
                emp.FirstName = request.FirstName;
                emp.LastName = request.LastName;
                await _employeeRepo.UpdateAsync(emp);
                await _unitOfWork.CommitTransactionAsync();
            }
        }

        return await GetProfileAsync(userId, role);
    }

    public async Task RequestEmailChangeAsync(string userId, string newEmail)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) throw new InvalidOperationException("User not found.");

        var existingEmail = await _userManager.FindByEmailAsync(newEmail);
        if (existingEmail != null) throw new InvalidOperationException("This email address is already in use by another account.");

        // Invalidate any highly active previous tokens natively
        var activeTokens = await _otpRepo.FindAsync(o => o.UserId == userId && o.Purpose == "EmailChange" && !o.IsUsed);
        foreach (var t in activeTokens)
        {
            t.IsUsed = true;
            await _otpRepo.UpdateAsync(t);
        }

        // Generate 6-digit numeric OTP securely
        var otpCode = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
        var hashedOtp = HashPin(otpCode);

        var token = new OtpToken
        {
            UserId = userId,
            Purpose = "EmailChange",
            NewEmail = newEmail,
            TokenHash = hashedOtp,
            ExpiresAt = DateTime.UtcNow.AddMinutes(15),
            IsUsed = false,
            CreatedAt = DateTime.UtcNow
        };

        await _otpRepo.AddAsync(token);
        await _unitOfWork.CommitTransactionAsync();

        // Email the current original email to confirm authorization natively
        _ = _emailService.SendEmailAsync(
            user.Email!,
            "HRA Platform: Security Code for Email Change",
            $"<h3>Security Verification</h3><p>You requested to change your email to <b>{newEmail}</b>.</p><p>Your secure authorization code is: <b style='font-size:24px; color:#2563eb;'>{otpCode}</b></p><p>This code expires in exactly 15 minutes.</p>"
        );
    }

    public async Task VerifyEmailChangeAsync(string userId, VerifyEmailChangeRequest request)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) throw new InvalidOperationException("User not found.");

        var activeTokens = await _otpRepo.FindAsync(o => o.UserId == userId && o.Purpose == "EmailChange" && !o.IsUsed && o.ExpiresAt > DateTime.UtcNow);
        var latestToken = activeTokens.OrderByDescending(t => t.CreatedAt).FirstOrDefault();

        if (latestToken == null) throw new InvalidOperationException("No active email change request found or token has expired.");
        if (latestToken.NewEmail != request.NewEmail) throw new InvalidOperationException("Email address mismatch on validation payload.");

        var hashedAttempt = HashPin(request.OtpCode);
        if (latestToken.TokenHash != hashedAttempt) throw new InvalidOperationException("Cryptographic OTP validation failed.");

        // Success - Flip the flag and enforce transition mapping natively
        latestToken.IsUsed = true;
        await _otpRepo.UpdateAsync(latestToken);

        // Core Identity Update
        user.Email = request.NewEmail;
        user.UserName = request.NewEmail;
        user.EmailConfirmed = true; // Auto-verify the new email by default
        await _userManager.UpdateAsync(user);

        // Cross-table Integrity mapping
        if (user.Role == "Employee" && user.EmployeeId.HasValue)
        {
            var emp = await _employeeRepo.GetByIdAsync(user.EmployeeId.Value);
            if (emp != null)
            {
                emp.Email = request.NewEmail;
                await _employeeRepo.UpdateAsync(emp);
            }
        }

        await _unitOfWork.CommitTransactionAsync();

        _ = _emailService.SendEmailAsync(
            request.NewEmail,
            "HRA Platform: Email Update Successful",
            $"<h3>Success</h3><p>Your HRA portal login was successfully migrated to this email address.</p>"
        );
    }

    private static string HashPin(string pin)
    {
        using var sha256 = SHA256.Create();
        var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(pin));
        return Convert.ToBase64String(bytes);
    }
}
