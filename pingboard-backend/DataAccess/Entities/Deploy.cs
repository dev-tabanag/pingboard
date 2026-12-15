using System.ComponentModel.DataAnnotations;
using DataAccess.Enums;

namespace DataAccess.Entities
{
    public class Deploy
    {
        [Required]
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid GitHubRepositoryId { get; set; }

        [Required]
        public DeploySource Source { get; set; }

        [MaxLength(100)]
        public string? Environment { get; set; }

        [Required]
        [MaxLength(64)]
        public string? CommitSha { get; set; }

        [Required]
        public string? CommitMessage { get; set; }

        [Required]
        [MaxLength(200)]
        public string? AuthorName { get; set; }

        [Required]
        [MaxLength(255)]
        public string? Branch { get; set; }

        [Required]
        [MaxLength(2048)]
        public string? CommitUrl { get; set; }

        [Required]
        public DateTime DeployedAt { get; set; }

        public GitHubRepository? GitHubRepository { get; set; }
        public ICollection<Incident> Incidents { get; set; } = new List<Incident>();
    }
}
