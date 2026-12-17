using DataAccess.Enums;

namespace API.Utilities
{
    // The result of one HTTP check, before it is saved as a CheckResult.
    public record CheckOutcome(bool IsUp, int? StatusCode, int? ResponseTimeMs, CheckErrorType ErrorType, string? ErrorMessage);
}
