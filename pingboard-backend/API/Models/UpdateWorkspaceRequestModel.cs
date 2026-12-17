using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    public class UpdateWorkspaceRequestModel
    {
        [Required]
        [StringLength(200)]
        public string Name { get; set; } = string.Empty;
    }
}
