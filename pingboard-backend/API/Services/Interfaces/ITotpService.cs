namespace API.Services.Interfaces
{
    // Time-based one-time codes (RFC 6238): the 6-digit codes of an authenticator app.
    public interface ITotpService
    {
        // A new random secret, as Base32 text.
        string GenerateSecret();

        // The otpauth:// address an authenticator app can add (also shown as a QR code by most apps).
        string BuildUri(string accountName, string secret);

        // True if the code is right for the current step or one step either side. `step` is the step that matched.
        bool Verify(string secret, string code, out long step);
    }
}
