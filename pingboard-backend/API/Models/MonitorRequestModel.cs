using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using DataAccess.Enums;

namespace API.Models
{
    // Used for both creating and editing a monitor (an edit replaces every field).
    public class MonitorRequestModel
    {
        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        // Must be an http or https address. The service checks it further (no internal addresses).
        [Required]
        [MaxLength(2048)]
        public string Url { get; set; } = string.Empty;

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public MonitorHttpMethod Method { get; set; } = MonitorHttpMethod.Get;

        // The status code that counts as "up", e.g. 200.
        [Range(100, 599)]
        public int ExpectedStatusCode { get; set; } = 200;

        // The plan sets the smallest allowed value (Free: 300).
        [Range(10, 86400)]
        public int IntervalSeconds { get; set; } = 300;

        [Range(1, 60)]
        public int TimeoutSeconds { get; set; } = 10;

        public bool FollowRedirects { get; set; } = true;

        // Optional: the page must contain this text. Not with the HEAD method (it has no body).
        [MaxLength(200)]
        public string? ExpectedKeyword { get; set; }

        // Optional, https only: fail the check when the SSL certificate expires within this many days.
        [Range(1, 90)]
        public int? SslExpiryWarnDays { get; set; }

        // Optional header name/value pairs sent with each check.
        public Dictionary<string, string>? RequestHeaders { get; set; }

        // Optional body, POST only.
        [MaxLength(10000)]
        public string? RequestBody { get; set; }
    }
}
