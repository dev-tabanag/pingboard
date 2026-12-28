using System.ComponentModel.DataAnnotations;

namespace DataAccess.Entities
{
    public class User
    {
        [Required]
        [Key]
        public Guid Id { get; set; }

        [Required]
        [MaxLength(320)]
        public string? Email { get; set; }

        [Required]
        public string? PasswordHash { get; set; }

        [Required]
        [MaxLength(200)]
        public string? FullName { get; set; }

        public bool EmailVerified { get; set; }

        // Owner of the whole application. Set only directly in the database, never through the API.
        public bool IsPlatformAdmin { get; set; }

        // A suspended account can't sign in or refresh a session. Set by a platform admin.
        public bool IsSuspended { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; }

        public ICollection<WorkspaceMember> WorkspaceMemberships { get; set; } = new List<WorkspaceMember>();
        public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
        public ICollection<UserToken> UserTokens { get; set; } = new List<UserToken>();
    }
}
