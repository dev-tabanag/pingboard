using System.Text.Json.Serialization;
using DataAccess.Enums;

namespace API.Models
{
    public class WorkspaceMemberResponseModel
    {
        public Guid UserId { get; set; }

        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public WorkspaceRole Role { get; set; }

        public DateTime JoinedAt { get; set; }
    }
}
