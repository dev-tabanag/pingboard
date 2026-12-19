using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    // An edit replaces both fields.
    public class UpdateGitHubRepositoryRequestModel
    {
        [Required]
        [MaxLength(255)]
        public string TrackedBranch { get; set; } = string.Empty;

        // Exactly the monitors this repository deploys to. A monitor belongs to one repository at most.
        [Required]
        public List<Guid>? MonitorIds { get; set; }
    }
}
