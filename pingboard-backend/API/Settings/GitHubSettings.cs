namespace API.Settings
{
    public class GitHubSettings
    {
        public const string SectionName = "GitHub";

        // The address GitHub can reach this API at (a tunnel or the production domain), used to show the webhook URL.
        // Empty = the address the request came in on, which GitHub can't reach when that is localhost.
        public string PublicApiUrl { get; set; } = string.Empty;
    }
}
