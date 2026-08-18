using System.Net;
using System.Net.Mail;

namespace CarParts.Api.Services;

public class EmailService
{
    private readonly IConfiguration _configuration;

    public EmailService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task SendEmailAsync(
        string to,
        string subject,
        string htmlBody,
        string? textBody = null
    )
    {
        var host =
            _configuration["SmtpSettings:Host"]
            ?? throw new InvalidOperationException("SMTP host is missing.");

        var port = _configuration.GetValue<int>("SmtpSettings:Port");

        var username =
            _configuration["SmtpSettings:Username"]
            ?? throw new InvalidOperationException("SMTP username is missing.");

        var password =
            _configuration["SmtpSettings:Password"]
            ?? throw new InvalidOperationException("SMTP password is missing.");

        var senderEmail =
            _configuration["SmtpSettings:SenderEmail"]
            ?? throw new InvalidOperationException("Sender email is missing.");

        var senderName = _configuration["SmtpSettings:SenderName"] ?? "CarParts";

        using var client = new SmtpClient(host, port)
        {
            EnableSsl = true,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(username, password),
        };

        using var message = new MailMessage
        {
            From = new MailAddress(senderEmail, senderName),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true,
        };

        message.To.Add(new MailAddress(to));

        if (!string.IsNullOrWhiteSpace(textBody))
        {
            var plainText = AlternateView.CreateAlternateViewFromString(
                textBody,
                null,
                "text/plain"
            );

            var html = AlternateView.CreateAlternateViewFromString(htmlBody, null, "text/html");

            message.AlternateViews.Add(plainText);
            message.AlternateViews.Add(html);
        }

        await client.SendMailAsync(message);
    }
}
