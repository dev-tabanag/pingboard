namespace API.Models
{
    public class AdminAuditEntryModel
    {
        public Guid Id { get; set; }

        public DateTime CreatedAt { get; set; }

        public string Action { get; set; } = string.Empty;

        public string EntityType { get; set; } = string.Empty;

        public Guid? EntityId { get; set; }

        public Guid? WorkspaceId { get; set; }

        // Who did it. Null if that account was deleted since.
        public string? AdminEmail { get; set; }

        // JSON text.
        public string Details { get; set; } = string.Empty;
    }
}
