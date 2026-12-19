namespace API.Models
{
    public class GitHubDeploymentPayloadModel
    {
        public string? Sha { get; set; }

        // The branch, tag or SHA that was deployed.
        public string? Ref { get; set; }

        public string? Environment { get; set; }

        public string? Description { get; set; }

        public GitHubPersonPayloadModel? Creator { get; set; }
    }
}
