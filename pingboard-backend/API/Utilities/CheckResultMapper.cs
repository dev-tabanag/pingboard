using API.Models;
using DataAccess.Entities;

namespace API.Utilities
{
    // Used by both the monitors and the incidents services.
    public static class CheckResultMapper
    {
        public static CheckResultModel ToResponse(CheckResult check)
        {
            return new CheckResultModel
            {
                CheckedAt = check.CheckedAt,
                IsUp = check.IsUp,
                StatusCode = check.StatusCode,
                ResponseTimeMs = check.ResponseTimeMs,
                ErrorType = check.ErrorType,
                ErrorMessage = check.ErrorMessage
            };
        }
    }
}
