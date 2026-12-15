using System.ComponentModel.DataAnnotations;

namespace DataAccess.Entities
{
    public class RefreshToken
    {
        [Required]
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid UserId { get; set; }

        [Required]
        [MaxLength(128)]
        public string? TokenHash { get; set; }

        [Required]
        public DateTime ExpiresAt { get; set; }

        public DateTime? RevokedAt { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; }

        public User? User { get; set; }
    }
}
