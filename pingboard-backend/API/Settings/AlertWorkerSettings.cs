using System.ComponentModel.DataAnnotations;

namespace API.Settings
{
    public class AlertWorkerSettings
    {
        public const string SectionName = "AlertWorker";

        public bool Enabled { get; set; } = true;

        // How often to look for alerts waiting to be sent.
        [Range(1, 60)]
        public int PollIntervalSeconds { get; set; } = 3;

        // How many times one alert is tried before giving up.
        [Range(1, 10)]
        public int MaxAttempts { get; set; } = 4;

        // The wait after a failed try. It doubles each time (1, 2, 4 minutes with the defaults).
        [Range(1, 3600)]
        public int RetryDelaySeconds { get; set; } = 60;
    }
}
