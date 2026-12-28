using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    // Creates a status page, or replaces every field of one.
    public class StatusPageRequestModel
    {
        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        // The address: /status/{slug}.
        [Required]
        [StringLength(60, MinimumLength = 3, ErrorMessage = "The address must be 3 to 60 characters.")]
        [RegularExpression("^[a-z0-9]+(-[a-z0-9]+)*$", ErrorMessage = "The address can only use lower case letters, numbers and single hyphens between them.")]
        public string Slug { get; set; } = string.Empty;

        // False = only the workspace's members can see it.
        public bool IsPublic { get; set; }

        // The monitors on the page, in display order.
        [Required]
        [MaxLength(200)]
        public List<StatusPageMonitorModel>? Monitors { get; set; }
    }
}
