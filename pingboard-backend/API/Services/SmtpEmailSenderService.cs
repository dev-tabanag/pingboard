using API.Services.Interfaces;
using API.Settings;
using API.Utilities;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace API.Services
{
    public class SmtpEmailSenderService : IEmailSenderService
    {
        private readonly SmtpSettings _settings;
        private readonly ILogger<SmtpEmailSenderService> _logger;

        public SmtpEmailSenderService(IOptions<SmtpSettings> settings, ILogger<SmtpEmailSenderService> logger)
        {
            _settings = settings.Value;
            _logger = logger;
        }

        public async Task<bool> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            if (!_settings.IsConfigured)
            {
                _logger.LogWarning(
                    "Email \"{Subject}\" to {To} was not sent: SMTP is not configured (set Smtp:Username and Smtp:Password).",
                    message.Subject, message.To);
                return false;
            }

            try
            {
                var fromAddress = string.IsNullOrWhiteSpace(_settings.FromAddress) ? _settings.Username : _settings.FromAddress;

                var mimeMessage = new MimeMessage();
                mimeMessage.From.Add(new MailboxAddress(_settings.FromName, fromAddress));
                mimeMessage.To.Add(MailboxAddress.Parse(message.To));
                mimeMessage.Subject = message.Subject;
                mimeMessage.Body = new BodyBuilder { HtmlBody = message.HtmlBody, TextBody = message.TextBody }.ToMessageBody();

                using var client = new SmtpClient { Timeout = 15_000 };
                await client.ConnectAsync(_settings.Host, _settings.Port, SecureSocketOptions.StartTls, cancellationToken);
                await client.AuthenticateAsync(_settings.Username, _settings.Password, cancellationToken);
                await client.SendAsync(mimeMessage, cancellationToken);
                await client.DisconnectAsync(true, cancellationToken);

                return true;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // The SMTP server is an outside service: its failures are expected, so they are logged and reported
                // as "not sent" instead of becoming a 500 for the user.
                _logger.LogError(ex, "Email \"{Subject}\" to {To} could not be sent.", message.Subject, message.To);
                return false;
            }
        }
    }
}
