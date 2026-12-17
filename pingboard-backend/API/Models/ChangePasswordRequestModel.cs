using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    public class ChangePasswordRequestModel
    {
        [Required]
        [MaxLength(128)]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required]
        [StringLength(128, MinimumLength = 8)]
        public string NewPassword { get; set; } = string.Empty;
    }
}
