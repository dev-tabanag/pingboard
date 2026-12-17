using System.Text.Json.Serialization;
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
    }
}
