using DataAccess.Enums;

namespace API.Utilities
{
    public static class WorkspaceRoleExtensions
    {
        // True if this role has at least the permissions of the required role (Owner > Admin > Member).
        public static bool IsAtLeast(this WorkspaceRole role, WorkspaceRole required)
        {
            return Rank(role) >= Rank(required);
        }

        // Explicit ranks, so the check does not depend on the order of the enum values.
        private static int Rank(WorkspaceRole role) => role switch
        {
            WorkspaceRole.Owner => 3,
            WorkspaceRole.Admin => 2,
            WorkspaceRole.Member => 1,
            _ => 0
        };
    }
}
