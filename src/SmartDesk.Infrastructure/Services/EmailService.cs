using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;
using SmartDesk.Application.Interfaces;

namespace SmartDesk.Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, ILogger<EmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task SendAsync(string toEmail, string toName, string subject, string htmlBody)
    {
        var host     = _config["Email:SmtpHost"];
        var username = _config["Email:Username"];
        var password = _config["Email:Password"];
        var fromEmail = _config["Email:FromEmail"];
        var fromName  = _config["Email:FromName"] ?? "SmartDesk";

        // Skip silently when SMTP is not configured (dev without email setup)
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(fromEmail))
        {
            _logger.LogInformation("Email skipped (SMTP not configured): {Subject} → {To}", subject, toEmail);
            return;
        }

        if (!int.TryParse(_config["Email:SmtpPort"], out var port))
            port = 587;

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(fromName, fromEmail));
        message.To.Add(new MailboxAddress(toName, toEmail));
        message.Subject = subject;
        var appUrl = _config["App:WebUrl"] ?? "http://localhost:5173";
        message.Body = new TextPart("html")
        {
            Text = htmlBody.Replace(EmailTemplates.AppUrlToken, appUrl.TrimEnd('/'))
        };

        try
        {
            using var client = new SmtpClient();
            await client.ConnectAsync(host, port, SecureSocketOptions.StartTls);
            await client.AuthenticateAsync(username, password);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
            _logger.LogInformation("Email sent: {Subject} → {To}", subject, toEmail);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Email failed: {Subject} → {To}: {Error}", subject, toEmail, ex.Message);
        }
    }
}
