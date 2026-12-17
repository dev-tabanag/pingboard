using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    public class UpdateUserRequestModel
    {
        [Required]
        [StringLength(200)]
        public string FullName { get; set; } = string.Empty;

        // Changing the email marks it as unverified again.
        [Required]
        [EmailAddress]
        [MaxLength(320)]
        public string Email { get; set; } = string.Empty;
    }
}
