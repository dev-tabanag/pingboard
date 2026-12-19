using DataAccess.Entities;

namespace API.Settings
{
    // Bound from the "PlanLimits" section of appsettings. Lets a limit be switched off while developing or demoing.
    // Leave everything on (the default) in production.
    public class PlanLimitSettings
    {
        public const string SectionName = "PlanLimits";

        // The shortest interval allowed when the plan's minimum is not enforced (development only).
        public const int DevelopmentMinIntervalSeconds = 10;

        // When false, the plan's MaxMembers is not enforced when inviting or accepting an invitation.
        public bool EnforceMemberLimit { get; set; } = true;

        // When false, a monitor can check as often as every 10 seconds whatever the plan says.
        public bool EnforceMinInterval { get; set; } = true;

        // When false, every plan may connect GitHub repositories.
        public bool EnforceGitHubIntegration { get; set; } = true;

        public bool AllowsGitHub(Plan plan) => !EnforceGitHubIntegration || plan.GitHubIntegration;

        // The smallest check interval this workspace may use.
        public int GetMinIntervalSeconds(Plan plan) =>
            EnforceMinInterval ? plan.MinIntervalSeconds : Math.Min(plan.MinIntervalSeconds, DevelopmentMinIntervalSeconds);
    }
}
