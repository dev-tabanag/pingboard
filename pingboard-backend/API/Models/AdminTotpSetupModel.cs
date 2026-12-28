namespace API.Models
{
    public class AdminTotpSetupModel
    {
        // Base32 secret to type into an authenticator app.
        public string Secret { get; set; } = string.Empty;

        // otpauth:// address for apps that can open it.
        public string Uri { get; set; } = string.Empty;
    }
}
