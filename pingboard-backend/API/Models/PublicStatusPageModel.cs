using System.Text.Json.Serialization;

namespace API.Models
{
    // What anyone with the link sees. Never add URLs, request settings, error messages, deploys or ids here.
    public class PublicStatusPageModel
    {
        public string Title { get; set; } = string.Empty;

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public PublicOverallStatusModel Status { get; set; }

        public List<PublicStatusMonitorModel> Monitors { get; set; } = [];

        // Ongoing incidents and those of the last 30 days, newest first.
        public List<PublicStatusIncidentModel> Incidents { get; set; } = [];

        // When these numbers were calculated.
        public DateTime UpdatedAt { get; set; }
    }
}
