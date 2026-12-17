using System.Text.Json;
using System.Text.Json.Serialization;
using DataAccess.Entities;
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

        // Maps a monitor to the model that is safe to return. `includeSecrets` is false for plain Members.
        public static MonitorResponseModel FromEntity(UptimeMonitor monitor, bool includeSecrets, CheckResult? lastCheck = null)
        {
            return new MonitorResponseModel
            {
                Id = monitor.Id,
                Name = monitor.Name!,
                Url = monitor.Url!,
                Method = monitor.Method,
                ExpectedStatusCode = monitor.ExpectedStatusCode,
                IntervalSeconds = monitor.IntervalSeconds,
                TimeoutSeconds = monitor.TimeoutSeconds,
                FollowRedirects = monitor.FollowRedirects,
                RequestHeaders = includeSecrets && monitor.RequestHeaders is not null
                    ? JsonSerializer.Deserialize<Dictionary<string, string>>(monitor.RequestHeaders)
                    : null,
                RequestBody = includeSecrets ? monitor.RequestBody : null,
                IsActive = monitor.IsActive,
                CurrentStatus = monitor.CurrentStatus,
                LastCheckedAt = monitor.LastCheckedAt,
                LastStatusCode = lastCheck?.StatusCode,
                LastResponseTimeMs = lastCheck?.ResponseTimeMs,
                LastErrorMessage = lastCheck?.ErrorMessage,
                CreatedAt = monitor.CreatedAt
            };
        }
    }
}
