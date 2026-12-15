using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Entities
{
    public class Plan
    {
        [Required]
        [Key]
        public Guid Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string? Name { get; set; }

        public int MaxMonitors { get; set; }

        public int MinIntervalSeconds { get; set; }

        public int MaxMembers { get; set; }

        public int MaxStatusPages { get; set; }

        public bool GitHubIntegration { get; set; }

        // How many days raw CheckResults are kept before the daily job deletes them.
        public int CheckRetentionDays { get; set; }

        [Precision(10, 2)]
        public decimal PriceMonthly { get; set; }

        [MaxLength(100)]
        public string? StripePriceId { get; set; }

        public ICollection<Workspace> Workspaces { get; set; } = new List<Workspace>();
    }
}
