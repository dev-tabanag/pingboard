using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    public class AdminSetPlanRequestModel
    {
        [Required]
        public Guid? PlanId { get; set; }

        // Why the plan was changed by hand. Kept in the audit log.
        [MaxLength(500)]
        public string? Reason { get; set; }
    }
}
