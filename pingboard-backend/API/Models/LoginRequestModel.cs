using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    public class LoginRequestModel
    {
        [Required]
        [MaxLength(320)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MaxLength(128)]
        public string Password { get; set; } = string.Empty;
    }
}
