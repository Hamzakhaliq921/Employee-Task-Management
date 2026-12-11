namespace LoginSystem.Services
{
    public static class AttendanceTime
    {
        // Change this if your office is in another time zone
        private static readonly TimeZoneInfo Zone =
            TimeZoneInfo.FindSystemTimeZoneById("Pakistan Standard Time");

        public static DateTime ToLocal(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc, Zone);

        public static string Hours(TimeSpan t) => $"{(int)t.TotalHours}h {t.Minutes:00}m";
    }
}