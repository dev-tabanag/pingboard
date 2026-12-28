namespace API.Models
{
    // The checks all monitors made on one day.
    public class AdminDayChecksModel
    {
        public DateOnly Date { get; set; }

        public long TotalChecks { get; set; }

        public long UpChecks { get; set; }
    }
}
