namespace API.Models
{
    // A status page as the workspace's members manage it. What visitors see is PublicStatusPageModel.
    public class StatusPageResponseModel
    {
        public Guid Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Slug { get; set; } = string.Empty;

        public bool IsPublic { get; set; }

        // In display order.
        public List<StatusPageMonitorModel> Monitors { get; set; } = [];

        public DateTime CreatedAt { get; set; }
    }
}
