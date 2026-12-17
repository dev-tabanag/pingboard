using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    public class RefreshTokenRequestModel
    {
        [Required]
        [MaxLength(512)]
        public string RefreshToken { get; set; } = string.Empty;
    }
}
