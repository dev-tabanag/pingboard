using System.Text.Json.Serialization;
using DataAccess.Entities;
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

        // Maps a membership (with User loaded) to the model that is safe to return.
        public static WorkspaceMemberResponseModel FromEntity(WorkspaceMember member)
        {
            return new WorkspaceMemberResponseModel
            {
                UserId = member.UserId,
                FullName = member.User!.FullName!,
                Email = member.User.Email!,
                Role = member.Role,
                JoinedAt = member.JoinedAt
            };
        }
    }
}
