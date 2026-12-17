namespace API.Models
{
    // One point of the response-time chart: a time bucket (an hour, six hours or a day, depending on the range).
    public class ResponseTimePointModel
    {
        // Start of the bucket, in UTC.
        public DateTime Time { get; set; }

        // Average over the successful checks in the bucket. Null when the bucket has none.
        public int? AverageMs { get; set; }

        public int? MaxMs { get; set; }
    }
}
