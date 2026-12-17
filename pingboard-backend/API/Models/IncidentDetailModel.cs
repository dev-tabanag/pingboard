namespace API.Models
{
    // One incident plus the checks recorded while it lasted, for the incident detail page.
    public class IncidentDetailModel : IncidentResponseModel
    {
        // Newest first, at most 100.
        public List<CheckResultModel> Checks { get; set; } = [];
    }
}
