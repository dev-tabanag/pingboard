using System.ComponentModel.DataAnnotations;

namespace API.Settings
{
    // Bound from the "MonitorWorker" section of appsettings.
    public class MonitorWorkerSettings
    {
        public const string SectionName = "MonitorWorker";

        // Set to false to run the API without checking monitors (for example, in tests that create monitors).
        public bool Enabled { get; set; } = true;

        // How often the worker looks for monitors that are due.
        [Range(1, 60)]
        public int PollIntervalSeconds { get; set; } = 2;

        // The most checks running at the same time in one API instance.
        [Range(1, 200)]
        public int MaxConcurrentChecks { get; set; } = 20;

        // After the first failed check, check again this soon (or at the normal interval, if that is shorter)
        // to confirm the failure before the monitor is marked Down.
        [Range(5, 300)]
        public int RetryDelaySeconds { get; set; } = 30;
    }
}
