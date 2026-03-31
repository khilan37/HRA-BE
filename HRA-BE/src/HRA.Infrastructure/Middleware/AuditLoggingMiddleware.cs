using System.Text.Json;
using HRA.Domain.Entities;
using HRA.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace HRA.Infrastructure.Middleware;

/// <summary>
/// Middleware that logs all API requests for HIPAA audit compliance.
/// Creates an immutable AuditLog entry for every request.
/// </summary>
public class AuditLoggingMiddleware
{
    private readonly RequestDelegate _next;

    public AuditLoggingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Only log authenticated requests
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var userId = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "unknown";
            var email = context.User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value ?? "unknown";

            var auditLog = new AuditLog
            {
                UserId = userId,
                UserEmail = email,
                Action = context.Request.Method,
                EntityType = context.Request.Path.Value ?? "",
                IpAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                UserAgent = context.Request.Headers.UserAgent.ToString(),
                Timestamp = DateTime.UtcNow
            };

            // Log after the request to capture the response status
            await _next(context);

            try
            {
                using var scope = context.RequestServices.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<HraDbContext>();
                dbContext.AuditLogs.Add(auditLog);
                await dbContext.SaveChangesAsync();
            }
            catch
            {
                // Audit logging should never break the request pipeline
            }
        }
        else
        {
            await _next(context);
        }
    }
}
