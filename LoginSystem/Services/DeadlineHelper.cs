using System.Globalization;
using LoginSystem.Models;

namespace LoginSystem.Services
{
    public static class DeadlineHelper
    {
        private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Karachi");
        private const string InputFormat = "yyyy-MM-ddTHH:mm";

        public static DateTime ToLocal(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc, Zone);

        public static string ToInput(DateTime? utc) =>
            utc == null ? "" : ToLocal(utc.Value).ToString(InputFormat, CultureInfo.InvariantCulture);

        public static string Status(TodoItem t)
        {
            if (t.IsDone) return "Completed";
            if (t.DeadlineUtc == null) return "No deadline";
            var now = DateTime.UtcNow;
            if (t.DeadlineUtc.Value <= now) return "Overdue";
            return ToLocal(t.DeadlineUtc.Value).Date == ToLocal(now).Date ? "Due Today" : "Upcoming";
        }

        public static bool IsDueSoon(TodoItem t) =>
            !t.IsDone && t.DeadlineUtc > DateTime.UtcNow && t.DeadlineUtc <= DateTime.UtcNow.AddHours(24);

        // Server validation. current = the saved deadline (null when creating).
        public static bool TryRead(string? input, DateTime? current, out DateTime? utc, out string error)
        {
            utc = null;
            error = "";
            if (string.IsNullOrWhiteSpace(input)) return true;   // no deadline

            if (!DateTime.TryParseExact(input, InputFormat, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var local))
            {
                error = "Enter a valid date and time.";
                return false;
            }

            // unchanged value: keep it, even if it is already overdue
            if (current != null && input == ToInput(current))
            {
                utc = current;
                return true;
            }

            if (local <= ToLocal(DateTime.UtcNow)) error = "Deadline must be in the future.";
            else if (local > ToLocal(DateTime.UtcNow).AddYears(5)) error = "Deadline cannot be more than 5 years ahead.";
            if (error != "") return false;

            utc = TimeZoneInfo.ConvertTimeToUtc(local, Zone);
            return true;
        }
    }
}