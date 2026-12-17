using System.Text.Json.Serialization;
using DataAccess.Enums;

namespace API.Models
{
    public class UpdateMemberRoleRequestModel
    {
        // Admin or Member. The Owner's role cannot be changed.
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public WorkspaceRole Role { get; set; }
    }
}
