namespace DataAccess.Enums
{
    public enum CheckErrorType
    {
        None,
        Dns,
        Timeout,
        Ssl,
        ConnectionRefused,
        UnexpectedStatus,
        // The address is private or internal, so the worker refused to connect (SSRF protection).
        Blocked,
        Other,
        // The page answered, but the text the monitor looks for is not in it.
        KeywordMissing,
        // The page answered, but its SSL certificate expires soon (or has expired).
        CertificateExpiring
    }
}
