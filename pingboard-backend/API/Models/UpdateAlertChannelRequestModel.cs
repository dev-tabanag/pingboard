using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    public class UpdateAlertChannelRequestModel
    {
        // Nullable so that leaving it out is an error instead of silently meaning "off".
        [Required]
        public bool? IsActive { get; set; }
    }
}
