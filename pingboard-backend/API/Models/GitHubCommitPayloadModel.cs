namespace API.Models
{
    public class GitHubCommitPayloadModel
    {
        // The commit SHA.
        public string? Id { get; set; }

        public string? Message { get; set; }

        public GitHubPersonPayloadModel? Author { get; set; }
    }
}
