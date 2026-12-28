namespace API.Models
{
    public class AdminHealthModel
    {
        public bool DatabaseOk { get; set; }

        public DateTime ServerTime { get; set; }

        public int ActiveMonitors { get; set; }

        // The newest check of any monitor. Null if none ran yet.
        public DateTime? LastCheckAt { get; set; }

        public int MonitorsCheckedLastHour { get; set; }

        // Active monitors whose next check is more than 2 minutes late: the monitor worker may be stuck.
        public int OverdueMonitors { get; set; }

        public int PendingAlerts { get; set; }

        public int FailedAlertsLast24Hours { get; set; }

        public int OngoingIncidents { get; set; }

        public bool EmailConfigured { get; set; }

        public bool BillingConfigured { get; set; }

        // True when billing is the built-in demo (no payment provider).
        public bool BillingDemo { get; set; }
    }
}
