namespace API.Models
{
    // One day of a chart: how many of something happened.
    public class AdminDayCountModel
    {
        public DateOnly Date { get; set; }

        public int Count { get; set; }
    }
}
