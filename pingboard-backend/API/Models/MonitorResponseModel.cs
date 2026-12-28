using System.Text.Json.Serialization;
using DataAccess.Enums;

namespace API.Models
{
    public class MonitorResponseModel
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Url { get; set; } = string.Empty;

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public MonitorHttpMethod Method { get; set; }

        public int ExpectedStatusCode { get; set; }

        public int IntervalSeconds { get; set; }

        public int TimeoutSeconds { get; set; }

        public bool FollowRedirects { get; set; }

        public string? ExpectedKeyword { get; set; }

        public int? SslExpiryWarnDays { get; set; }

        // When the SSL certificate expires, as of the last probe (null until probed, or without a warning set).
        public DateTime? SslExpiresAt { get; set; }

        // Only filled in for Owners and Admins: headers and bodies often hold secrets such as API tokens.
        public Dictionary<string, string>? RequestHeaders { get; set; }

        public string? RequestBody { get; set; }

        public bool IsActive { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public MonitorStatus CurrentStatus { get; set; }

        public DateTime? LastCheckedAt { get; set; }

        // What the most recent check found.
        public int? LastStatusCode { get; set; }

        public int? LastResponseTimeMs { get; set; }

        public string? LastErrorMessage { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
