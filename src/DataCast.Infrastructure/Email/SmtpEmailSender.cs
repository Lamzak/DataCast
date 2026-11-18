using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;
using DataCast.Application.Common.Interfaces;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DataCast.Infrastructure.Email;

// .NET's own SMTP client: works with any provider's SMTP (e.g. a free Brevo or Resend tier) and needs no package.
internal sealed class SmtpEmailSender : IEmailSender
{
    private readonly EmailOptions _options;
    private readonly string _pickupFolder;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IOptions<EmailOptions> options, IHostEnvironment environment, ILogger<SmtpEmailSender> logger)
    {
        _options = options.Value;
        _pickupFolder = Path.GetFullPath(Path.Combine(environment.ContentRootPath, _options.PickupFolder));
        _logger = logger;
        Status = UsesSmtp
            ? new EmailStatus(true, $"{_options.SmtpHost}:{_options.SmtpPort}", _options.FromAddress)
            : new EmailStatus(false, _pickupFolder, _options.FromAddress);
    }

    public EmailStatus Status { get; }

    private bool UsesSmtp => !string.IsNullOrWhiteSpace(_options.SmtpHost);

    public async Task<bool> SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        try
        {
            using var mail = new MailMessage
            {
                From = new MailAddress(_options.FromAddress, _options.FromName),
                Subject = message.Subject,
                SubjectEncoding = Encoding.UTF8,
                Body = message.Text,
                BodyEncoding = Encoding.UTF8,
                IsBodyHtml = false
            };
            mail.To.Add(message.To);
            mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(message.Html, Encoding.UTF8, MediaTypeNames.Text.Html));

            using var client = CreateClient();
            await client.SendMailAsync(mail, cancellationToken);

            // Logs the subject only: email addresses stay out of the logs.
            _logger.LogInformation("Email \"{Subject}\" sent ({Target})", message.Subject, UsesSmtp ? "SMTP" : "file");
            return true;
        }
        catch (Exception ex) when (ex is SmtpException or FormatException or IOException or InvalidOperationException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "Email \"{Subject}\" could not be sent", message.Subject);
            return false;
        }
    }

    private SmtpClient CreateClient()
    {
        if (!UsesSmtp)
        {
            Directory.CreateDirectory(_pickupFolder);
            return new SmtpClient
            {
                DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
                PickupDirectoryLocation = _pickupFolder
            };
        }

        var client = new SmtpClient(_options.SmtpHost, _options.SmtpPort) { EnableSsl = _options.EnableSsl };
        if (!string.IsNullOrEmpty(_options.UserName))
            client.Credentials = new NetworkCredential(_options.UserName, _options.Password);
        return client;
    }
}
