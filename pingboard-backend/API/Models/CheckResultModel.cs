using System.Text.Json.Serialization;
using DataAccess.Entities;
using DataAccess.Enums;

namespace API.Models
{
    public class CheckResultModel
    {
        public DateTime CheckedAt { get; set; }

        public bool IsUp { get; set; }

        public int? StatusCode { get; set; }

        public int? ResponseTimeMs { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public CheckErrorType ErrorType { get; set; }

        public string? ErrorMessage { get; set; }

        public static CheckResultModel FromEntity(CheckResult check)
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
