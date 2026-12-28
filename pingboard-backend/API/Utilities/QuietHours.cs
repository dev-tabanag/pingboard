namespace API.Utilities
{
    // Quiet hours: a daily window (in the workspace's own time) in which alerts wait instead of going out.
    public static class QuietHours
    {
        // The moment an alert raised at `nowUtc` may go out: `nowUtc` itself, or the end of the quiet window it falls in.
        public static DateTime NextAllowed(DateTime nowUtc, int? startMinute, int? endMinute, int utcOffsetMinutes)
        {
            if (startMinute is null || endMinute is null || startMinute == endMinute)
            {
                return nowUtc;
            }

            var start = startMinute.Value;
            var end = endMinute.Value;
            var local = nowUtc.AddMinutes(utcOffsetMinutes);
            var minute = local.Hour * 60 + local.Minute;

            // A window like 22:00-07:00 crosses midnight.
            var isQuiet = start < end ? minute >= start && minute < end : minute >= start || minute < end;
            if (!isQuiet)
            {
                return nowUtc;
            }

            var endsToday = start < end || minute < end;
            var endLocal = local.Date.AddMinutes(end).AddDays(endsToday ? 0 : 1);
            return DateTime.SpecifyKind(endLocal.AddMinutes(-utcOffsetMinutes), DateTimeKind.Utc);
        }
    }
}
