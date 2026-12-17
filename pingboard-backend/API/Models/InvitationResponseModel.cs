using System.Text.Json.Serialization;
using DataAccess.Entities;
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

        // Maps an Invitation (with InvitedByUser loaded) to the model that is safe to return (never the token hash).
        public static InvitationResponseModel FromEntity(Invitation invitation)
        {
            return new InvitationResponseModel
            {
                Id = invitation.Id,
                Email = invitation.Email!,
                Role = invitation.Role,
                InvitedByName = invitation.InvitedByUser!.FullName!,
                ExpiresAt = invitation.ExpiresAt
            };
        }
    }
}
