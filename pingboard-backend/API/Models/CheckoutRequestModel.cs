using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    public class CheckoutRequestModel
    {
        [Required]
        public Guid? PlanId { get; set; }
    }
}
