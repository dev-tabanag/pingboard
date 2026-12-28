using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    public class CreateAlertChannelRequestModel
    {
        // "Email", "Webhook" or "Discord". Leaving it out means "Email".
        [MaxLength(20)]
        public string? Type { get; set; }

        // An email address, a webhook URL or a Discord webhook URL, depending on Type.
        [Required]
        [MaxLength(2048)]
        public string Target { get; set; } = string.Empty;
    }
}
