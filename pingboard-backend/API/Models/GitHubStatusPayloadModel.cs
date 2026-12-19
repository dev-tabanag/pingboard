namespace API.Models
{
    public class GitHubStatusPayloadModel
    {
        // "success", "failure", "in_progress", ...
        public string? State { get; set; }

        public string? Environment { get; set; }
    }
}
