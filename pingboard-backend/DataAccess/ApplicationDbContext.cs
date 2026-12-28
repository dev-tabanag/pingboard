using DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace DataAccess
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public virtual DbSet<User> Users { get; set; }
        public virtual DbSet<RefreshToken> RefreshTokens { get; set; }
        public virtual DbSet<UserToken> UserTokens { get; set; }
        public virtual DbSet<Workspace> Workspaces { get; set; }
        public virtual DbSet<WorkspaceMember> WorkspaceMembers { get; set; }
        public virtual DbSet<Invitation> Invitations { get; set; }
        public virtual DbSet<Plan> Plans { get; set; }
        public virtual DbSet<UptimeMonitor> Monitors { get; set; }
        public virtual DbSet<CheckResult> CheckResults { get; set; }
        public virtual DbSet<MonitorDailyStat> MonitorDailyStats { get; set; }
        public virtual DbSet<Incident> Incidents { get; set; }
        public virtual DbSet<GitHubRepository> GitHubRepositories { get; set; }
        public virtual DbSet<Deploy> Deploys { get; set; }
        public virtual DbSet<ProcessedWebhookEvent> ProcessedWebhookEvents { get; set; }
        public virtual DbSet<AlertChannel> AlertChannels { get; set; }
        public virtual DbSet<AlertLog> AlertLogs { get; set; }
        public virtual DbSet<StatusPage> StatusPages { get; set; }
        public virtual DbSet<StatusPageMonitor> StatusPageMonitors { get; set; }
        public virtual DbSet<AuditLog> AuditLogs { get; set; }
        public virtual DbSet<Invoice> Invoices { get; set; }
        public virtual DbSet<MaintenanceWindow> MaintenanceWindows { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Picks up every IEntityTypeConfiguration<T> class in the Configurations folder.
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        }
    }
}
