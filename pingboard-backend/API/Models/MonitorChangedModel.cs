namespace API.Models
{
    // The live message about one monitor. It only says *what* changed: the web app then loads the data through the
    // normal API, so the usual permission rules apply.
    public class MonitorChangedModel
    {
        public Guid WorkspaceId { get; set; }

        public Guid MonitorId { get; set; }

        // The monitor went Up or Down, or it was added, edited, paused, resumed or deleted.
        public bool StatusChanged { get; set; }

        // An incident was opened, resolved or deleted.
        public bool IncidentsChanged { get; set; }
    }
}
