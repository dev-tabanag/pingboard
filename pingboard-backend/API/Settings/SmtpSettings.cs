namespace API.Settings
{
    // Bound from the "Smtp" section of appsettings. Used to send emails (invitations, ...).
    // Host, Port and FromName are in appsettings.json. Keep Username and Password out of source control:
    // use `dotnet user-secrets` locally and the Smtp__Username / Smtp__Password environment variables in production.
    // For Gmail the password is an App Password (Google Account > Security > 2-Step Verification > App passwords).
    public class SmtpSettings
    {
        public const string SectionName = "Smtp";

        public string Host { get; set; } = "smtp.gmail.com";

        // 587 = STARTTLS.
        public int Port { get; set; } = 587;

        public string Username { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        // The sender address. Defaults to Username, because Gmail only sends from the signed-in address.
        public string FromAddress { get; set; } = string.Empty;

        public string FromName { get; set; } = "PingBoard";

        // Emails are skipped (and logged) until a username and password are set.
        public bool IsConfigured => !string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(Password);
    }
}
