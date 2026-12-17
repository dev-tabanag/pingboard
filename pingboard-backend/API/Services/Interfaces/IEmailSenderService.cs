using API.Utilities;

namespace API.Services.Interfaces
{
    public interface IEmailSenderService
    {
        // Sends the email. Returns false if it could not be sent (email not configured, SMTP server down, bad
        // credentials, ...). The failure is logged, not thrown, so a caller can carry on without the email.
        Task<bool> SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
    }
}
