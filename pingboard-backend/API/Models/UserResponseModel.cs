namespace API.Models
{
    public class UserResponseModel
    {
        public Guid Id { get; set; }

        public string Email { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public bool EmailVerified { get; set; }

        // True for the owner of the whole application: shows the admin area in the web app.
        public bool IsPlatformAdmin { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
