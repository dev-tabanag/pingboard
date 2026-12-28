using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    public class AdminCodeRequestModel
    {
        // The 6-digit code from the authenticator app.
        [Required]
        [StringLength(10, MinimumLength = 6)]
        public string Code { get; set; } = string.Empty;
    }
}
