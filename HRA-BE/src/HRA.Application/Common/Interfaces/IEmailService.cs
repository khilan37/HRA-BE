namespace HRA.Application.Common.Interfaces;

public interface IEmailService
{
    /// <summary>
    /// Transmits a high-priority system email using the configured SMTP gateway.
    /// </summary>
    Task SendEmailAsync(string toEmail, string subject, string htmlBody);
}
