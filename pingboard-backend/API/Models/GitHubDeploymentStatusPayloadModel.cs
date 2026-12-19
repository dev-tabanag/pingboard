using System.Text.Json.Serialization;

namespace API.Models
{
    // The parts of GitHub's "deployment_status" webhook that are used.
    public class GitHubDeploymentStatusPayloadModel
    {
        [JsonPropertyName("deployment_status")]
        public GitHubStatusPayloadModel? DeploymentStatus { get; set; }

        public GitHubDeploymentPayloadModel? Deployment { get; set; }
    }
}
