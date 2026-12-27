using System.Net.Http.Json;
using Finlay.PharmaVigilance.Application.IServices;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;

namespace Finlay.PharmaVigilance.Infrastructure.Email;

/// <summary>
/// Mail server of the institution: Email__Smtp__Host, Port, User, Password, From. The links to the
/// accounts travel in these messages, so without encryption nothing is sent unless Security=None.
/// </summary>
public class SmtpEmailService(IConfiguration configuration) : IEmailService
{
    private readonly IConfigurationSection _smtp = configuration.GetSection("Email:Smtp");

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_smtp["Host"]);

    public async Task SendAsync(string to, string subject, string html, CancellationToken cancellationToken = default)
    {
        var message = new MimeMessage { Subject = subject, Body = new TextPart("html") { Text = html } };
        message.From.Add(new MailboxAddress("Farmacovigilancia IFV", _smtp["From"] ?? _smtp["User"]));
        message.To.Add(MailboxAddress.Parse(to));

        using var client = new SmtpClient { Timeout = 20_000 };
        await client.ConnectAsync(_smtp["Host"], _smtp.GetValue("Port", 587), _smtp.GetValue("Security", SecureSocketOptions.StartTls), cancellationToken);
        if (!string.IsNullOrWhiteSpace(_smtp["User"]))
            await client.AuthenticateAsync(_smtp["User"], _smtp["Password"], cancellationToken);
        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}

/// <summary>EmailJS, used by the online pilot: a single template that receives the finished HTML.</summary>
public class EmailJsService(HttpClient http, IConfiguration configuration) : IEmailService
{
    private readonly IConfigurationSection _settings = configuration.GetSection("Email:EmailJS");

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_settings["ServiceId"]);

    public async Task SendAsync(string to, string subject, string html, CancellationToken cancellationToken = default)
    {
        var response = await http.PostAsJsonAsync("https://api.emailjs.com/api/v1.0/email/send", new
        {
            service_id = _settings["ServiceId"],
            template_id = _settings["HtmlTemplateId"],
            user_id = _settings["UserId"],
            accessToken = _settings["AccessToken"],
            template_params = new { email = to, subject, body = html }
        }, cancellationToken);

        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"EmailJS answered {(int)response.StatusCode}");
    }
}
