using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SportConnect.Application.Options;
using SportConnect.Application.Interfaces.External;

namespace SportConnect.Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly EmailSettings _settings;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IOptions<EmailSettings> options, ILogger<EmailService> logger)
    {
        _settings = options.Value;
        _logger = logger;
    }

    public async Task SendEmailAsync(string toEmail, string subject, string body)
    {
        if (string.IsNullOrWhiteSpace(_settings.Host) || string.IsNullOrWhiteSpace(_settings.Username))
        {
            _logger.LogInformation("[EMAIL MOCK] To: {ToEmail}, Subject: {Subject}, Body: {Body}", toEmail, subject, body);
            return;
        }

        var port = _settings.Port > 0 ? _settings.Port : 587;
        using var client = new SmtpClient(_settings.Host, port)
        {
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(_settings.Username, _settings.Password),
            EnableSsl = _settings.EnableSsl
        };

        using var mailMessage = new MailMessage
        {
            From = new MailAddress(string.IsNullOrWhiteSpace(_settings.FromEmail) ? _settings.Username : _settings.FromEmail, "SportConnect"),
            Subject = subject,
            Body = body,
            IsBodyHtml = true
        };

        mailMessage.To.Add(toEmail);

        await client.SendMailAsync(mailMessage);
    }
}
