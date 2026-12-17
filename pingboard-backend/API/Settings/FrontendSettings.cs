using System.ComponentModel.DataAnnotations;

namespace API.Settings
{
    // Bound from the "Frontend" section of appsettings. Links in emails (e.g. invitations) point here.
    public class FrontendSettings
    {
        public const string SectionName = "Frontend";

        // Public address of the web app, without a trailing slash. In production set Frontend__BaseUrl.
        [Required]
        [Url]
        public string BaseUrl { get; set; } = "http://localhost:5173";
    }
}
