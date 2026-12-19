using System.Text.Json.Serialization;

namespace API.Models
{
    // The parts of GitHub's "push" webhook that are used.
    public class GitHubPushPayloadModel
    {
        // e.g. "refs/heads/main"
        public string? Ref { get; set; }

        // True when the push deleted the branch.
        public bool Deleted { get; set; }

        [JsonPropertyName("head_commit")]
        public GitHubCommitPayloadModel? HeadCommit { get; set; }
    }
}
