namespace API.Models
{
    // A deploy in the deploys list: the same facts as on an incident, plus where it came from.
    public class DeployResponseModel : SuspectedDeployModel
    {
        public Guid RepositoryId { get; set; }

        // "acme/api"
        public string RepositoryName { get; set; } = string.Empty;

        public string? Environment { get; set; }
    }
}
