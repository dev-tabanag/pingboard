using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using DataAccess.Enums;

namespace API.Models
{
    public class CreateInvitationRequestModel
    {
        [Required]
        [EmailAddress]
        [MaxLength(320)]
        public string Email { get; set; } = string.Empty;

        // Admin or Member. An Owner can invite either; an Admin can only invite Members.
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public WorkspaceRole Role { get; set; } = WorkspaceRole.Member;
    }
}
