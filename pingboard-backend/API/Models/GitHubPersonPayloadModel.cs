namespace API.Models
{
    // A commit author has a name; a deployment's creator has a login.
    public class GitHubPersonPayloadModel
    {
        public string? Name { get; set; }

        public string? Login { get; set; }
    }
}
