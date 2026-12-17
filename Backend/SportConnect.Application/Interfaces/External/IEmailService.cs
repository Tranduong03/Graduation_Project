namespace SportConnect.Application.Interfaces.External;

public interface IEmailService
{
    Task SendEmailAsync(string toEmail, string subject, string body);
}
