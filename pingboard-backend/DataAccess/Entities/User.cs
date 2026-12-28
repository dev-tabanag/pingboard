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

        // Two-factor sign-in for the admin area (authenticator app). The secret is stored encrypted.
        [MaxLength(500)]
        public string? TotpSecret { get; set; }

        public bool TotpEnabled { get; set; }

        // The 30-second step of the last accepted code, so a code can't be used twice.
        public long TotpLastStep { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; }

        public ICollection<WorkspaceMember> WorkspaceMemberships { get; set; } = new List<WorkspaceMember>();
        public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
        public ICollection<UserToken> UserTokens { get; set; } = new List<UserToken>();
    }
}
