namespace API.Models
{
    public class AdminUserModel
    {
        public Guid Id { get; set; }

        public string Email { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public bool EmailVerified { get; set; }

        public bool IsSuspended { get; set; }

        public bool IsPlatformAdmin { get; set; }

        public int WorkspaceCount { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
