namespace API.Models
{
    // How many of the workspace's monitors are in each state. Every monitor is counted exactly once.
    public class DashboardCountsModel
    {
        public int Total { get; set; }

        public int Up { get; set; }

        public int Down { get; set; }

        // Active but not checked yet.
        public int Pending { get; set; }

        public int Paused { get; set; }
    }
}
