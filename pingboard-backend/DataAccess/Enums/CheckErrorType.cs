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
        Other
    }
}
