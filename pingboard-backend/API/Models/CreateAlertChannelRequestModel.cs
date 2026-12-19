using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    public class CreateAlertChannelRequestModel
    {
        [Required]
        [EmailAddress]
        [MaxLength(320)]
        public string Email { get; set; } = string.Empty;
    }
}
