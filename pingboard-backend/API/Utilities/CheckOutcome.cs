using DataAccess.Enums;

namespace API.Utilities
{
    // The result of one HTTP check, before it is saved as a CheckResult.
    // SslExpiresAt / SslCheckedAt are only filled when the certificate was probed during this check.
    public record CheckOutcome(
        bool IsUp,
        int? StatusCode,
        int? ResponseTimeMs,
        CheckErrorType ErrorType,
        string? ErrorMessage,
        DateTime? SslExpiresAt = null,
        DateTime? SslCheckedAt = null);
}
