namespace API.Models
{
    // One user with the workspaces they belong to and what admins did to their account.
    public class AdminUserDetailModel
    {
        public AdminUserModel User { get; set; } = new();

        public List<AdminUserWorkspaceModel> Workspaces { get; set; } = [];

        // The latest admin actions on this account, newest first.
        public List<AdminAuditEntryModel> Activity { get; set; } = [];
    }

    public class AdminUserWorkspaceModel
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Role { get; set; } = string.Empty;

        public string PlanName { get; set; } = string.Empty;

        public int MonitorCount { get; set; }

        public DateTime JoinedAt { get; set; }
    }
}
