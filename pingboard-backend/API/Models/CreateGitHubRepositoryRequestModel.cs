using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    public class CreateGitHubRepositoryRequestModel
    {
        // The account or organization, e.g. "acme" in acme/api.
        [Required]
        [RegularExpression("^[A-Za-z0-9-]{1,39}$", ErrorMessage = "That is not a GitHub account name.")]
        public string Owner { get; set; } = string.Empty;

        [Required]
        [RegularExpression(@"^(?!\.{1,2}$)[A-Za-z0-9._-]{1,100}$", ErrorMessage = "That is not a GitHub repository name.")]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(255)]
        public string TrackedBranch { get; set; } = "main";
    }
}
