namespace API.Models
{
    // A page of incidents plus the numbers the page header needs.
    public class IncidentListModel
    {
        // Newest first (by StartedAt).
        public List<IncidentResponseModel> Items { get; set; } = [];

        // How many incidents match the filters in total (more than Items when there are further pages).
        public int Total { get; set; }

        // Ongoing incidents in the whole workspace, whatever the filters are. Handy for a badge.
        public int OngoingCount { get; set; }
    }
}
