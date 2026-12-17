using System.Text.Json.Serialization;
using DataAccess.Enums;

namespace API.Models
{
    public class InvitationResponseModel
    {
        public Guid Id { get; set; }

        public string Email { get; set; } = string.Empty;

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public WorkspaceRole Role { get; set; }

        public string InvitedByName { get; set; } = string.Empty;

        public DateTime ExpiresAt { get; set; }
    }
}
