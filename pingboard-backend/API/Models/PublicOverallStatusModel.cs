namespace API.Models
{
    public enum PublicOverallStatusModel
    {
        // No monitor has a result yet (or the page has none).
        Unknown,
        Operational,
        PartialOutage,
        MajorOutage
    }
}
