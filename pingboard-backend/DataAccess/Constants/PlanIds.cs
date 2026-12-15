namespace DataAccess.Constants
{
    // Fixed IDs for the seeded plans, so code can refer to a plan (e.g. new workspaces start on Free)
    // without querying by name.
    public static class PlanIds
    {
        public static readonly Guid Free = new("00000000-0000-0000-0000-000000000001");
        public static readonly Guid Pro = new("00000000-0000-0000-0000-000000000002");
        public static readonly Guid Business = new("00000000-0000-0000-0000-000000000003");
    }
}
