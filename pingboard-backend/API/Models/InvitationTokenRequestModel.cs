using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    // The secret token from the invitation link.
    public class InvitationTokenRequestModel
    {
        [Required]
        [StringLength(200)]
        public string Token { get; set; } = string.Empty;
    }
}
