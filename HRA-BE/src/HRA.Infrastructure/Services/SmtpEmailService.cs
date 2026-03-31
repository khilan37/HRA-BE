using HRA.Application.Common.Interfaces;
using HRA.Domain.Entities;
using HRA.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Mail;

namespace HRA.Infrastructure.Services;

public class SmtpEmailService : IEmailService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(IServiceScopeFactory scopeFactory, ILogger<SmtpEmailService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public Task SendEmailAsync(string toEmail, string subject, string htmlBody)
    {
        // Execute background email safely by carving out an isolated Dependency Injection Scope
        // This guarantees the HTTP Request can finish and return 200 OK instantly while the DB/SMTP completes here.
        _ = Task.Run(async () =>
        {
            using var scope = _scopeFactory.CreateScope();
            var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
            var emailLogRepo = scope.ServiceProvider.GetRequiredService<IRepository<EmailLog>>();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            var log = new EmailLog
            {
                ToEmail = toEmail,
                Subject = subject,
                BodyHtml = htmlBody,
                Status = "Pending",
                CreatedAt = DateTime.UtcNow
            };
            
            await emailLogRepo.AddAsync(log);
            await unitOfWork.CommitTransactionAsync(); // Safe isolated scope flush

            try
            {
                var host = config["Smtp:Host"] ?? "smtp.gmail.com";
                var port = int.Parse(config["Smtp:Port"] ?? "587");
                var username = config["Smtp:Username"] ?? "noreply.hra.platform@gmail.com";
                var password = config["Smtp:Password"] ?? "sandbox-app-password";

                using var client = new System.Net.Mail.SmtpClient(host, port)
                {
                    Credentials = new NetworkCredential(username, password),
                    EnableSsl = true,
                    DeliveryMethod = SmtpDeliveryMethod.Network
                };

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(username, "HRA Platform System"),
                    Subject = subject,
                    Body = htmlBody,
                    IsBodyHtml = true
                };
                mailMessage.To.Add(toEmail);

                await client.SendMailAsync(mailMessage);

                log.Status = "Sent";
                log.SentAt = DateTime.UtcNow;
                _logger.LogInformation("Successfully dispatched {Subject} email to {Email}", subject, toEmail);
            }
            catch (Exception ex)
            {
                log.Status = "Failed";
                log.ErrorMessage = ex.Message;
                _logger.LogError(ex, "Failed to transmit SMTP email to {Email}", toEmail);
            }

            await emailLogRepo.UpdateAsync(log);
            await unitOfWork.CommitTransactionAsync();
        });

        // Resolve instantly for real-time Frontend reactivity
        return Task.CompletedTask;
    }
}
