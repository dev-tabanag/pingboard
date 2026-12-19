namespace API.Models
{
    // The answer to connecting a repository or making a new secret: the only times the secret is shown.
    public class GitHubRepositorySecretModel
    {
        public GitHubRepositoryResponseModel Repository { get; set; } = new();

        public string WebhookSecret { get; set; } = string.Empty;
    }
}
