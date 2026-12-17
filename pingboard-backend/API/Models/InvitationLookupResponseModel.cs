using System.Text.Json.Serialization;
using DataAccess.Entities;
using DataAccess.Enums;

namespace API.Models
{
    // What the "accept invitation" page shows before the person signs in.
    public class InvitationLookupResponseModel
    {
        // The address the invitation was sent to. The person must sign in with this email to accept.
        public string Email { get; set; } = string.Empty;

        public string WorkspaceName { get; set; } = string.Empty;

        public string InvitedByName { get; set; } = string.Empty;

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public WorkspaceRole Role { get; set; }

        // Maps an Invitation (with Workspace and InvitedByUser loaded).
        public static InvitationLookupResponseModel FromEntity(Invitation invitation)
        {
            return new InvitationLookupResponseModel
            {
                Email = invitation.Email!,
                WorkspaceName = invitation.Workspace!.Name!,
                InvitedByName = invitation.InvitedByUser!.FullName!,
                Role = invitation.Role
            };
        }
    }
}
