using HRA.Application.Interfaces;
using HRA.Domain.Interfaces;
using HRA.Infrastructure.Data;
using HRA.Infrastructure.Identity;
using HRA.Infrastructure.Repositories;
using HRA.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;

namespace HRA.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Database
        services.AddDbContext<HraDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection"),
                b => b.MigrationsAssembly(typeof(HraDbContext).Assembly.FullName)));

        // Identity
        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Password.RequiredLength = 8;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            options.User.RequireUniqueEmail = true;
        })
        .AddEntityFrameworkStores<HraDbContext>()
        .AddDefaultTokenProviders();

        // Repositories
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Services
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IClaimService, ClaimService>();
        services.AddScoped<IEmployeeEnrollmentService, EmployeeEnrollmentService>();
        services.AddScoped<IEmployerService, EmployerService>();
        services.AddScoped<IEmployerWorkforceService, EmployerWorkforceService>();
        services.AddScoped<IHraLedgerService, HraLedgerService>();
        services.AddScoped<IHraBalanceService, HraBalanceService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<HRA.Application.Common.Interfaces.IEmailService, SmtpEmailService>();
        services.AddHttpClient<ICmsMarketplaceService, CmsMarketplaceService>();
        services.AddScoped<IHrisIntegrationService, FinchHrisService>();
        services.AddScoped<IStateConfigService, StateConfigService>();
        services.AddScoped<HRA.Application.Common.Interfaces.IBlobStorageService, BlobStorageService>();
        services.AddScoped<GeminiOcrService>();
        services.AddScoped<TesseractOcrService>();
        services.AddScoped<IOcrService, OrchestratorOcrService>();
        services.AddScoped<IAutoApprovalEngine, AutoApprovalEngine>();
        services.AddScoped<INotificationService, NotificationService>();

        // Chatbot services
        services.AddScoped<TopicClassifierService>();
        services.AddScoped<ChatbotContextService>();
        
        services.AddTransient<Microsoft.SemanticKernel.Kernel>(sp =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            var apiKey = config["Gemini:ApiKey"] ?? string.Empty;
            var builder = Microsoft.SemanticKernel.Kernel.CreateBuilder();
            builder.AddGoogleAIGeminiChatCompletion("gemini-2.5-flash", apiKey);
            return builder.Build();
        });

        services.AddScoped<IChatbotService, GeminiChatbotService>();
        services.AddScoped<IAdminDashboardService, AdminDashboardService>();

        services.AddHttpClient();

        return services;
    }
}

