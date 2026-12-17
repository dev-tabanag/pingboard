using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    public class CreateWorkspaceRequestModel
    {
        // The company or team name. Surrounding spaces are trimmed.
        [Required]
        [StringLength(200)]
        public string Name { get; set; } = string.Empty;
    }
}
