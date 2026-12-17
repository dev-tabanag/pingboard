namespace API.Models
{
    // The time window a monitor's statistics are calculated over.
    // Last24Hours covers the last 24 whole hours. The others cover whole UTC days, ending with today
    // (Last7Days is today and the 6 days before it).
    public enum MonitorStatsRangeModel
    {
        Last24Hours,
        Last7Days,
        Last30Days,
        Last90Days
    }
}
