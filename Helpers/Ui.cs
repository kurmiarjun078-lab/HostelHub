using System;
using System.Globalization;

namespace HostelHub.Helpers
{
    // Pages mein baar-baar kaam aane wale chhote formatting helpers
    public static class Ui
    {
        // "Block A" + "204" => "A-204"
        public static string RoomLabel(string block, string room)
        {
            if (string.IsNullOrEmpty(room)) return "Not assigned";
            if (!string.IsNullOrEmpty(block) && block.StartsWith("Block ", StringComparison.OrdinalIgnoreCase)
                && block.Length > 6)
                return block.Substring(6) + "-" + room;
            return room;
        }

        public static string Ordinal(int n)
        {
            int lastTwo = n % 100;
            if (lastTwo >= 11 && lastTwo <= 13) return n + "th";
            switch (n % 10)
            {
                case 1: return n + "st";
                case 2: return n + "nd";
                case 3: return n + "rd";
                default: return n + "th";
            }
        }

        public static string Initial(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "?";
            return name.Trim().Substring(0, 1).ToUpperInvariant();
        }

        public static string Initials(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "?";
            string[] parts = name.Trim().Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1) return parts[0].Substring(0, 1).ToUpperInvariant();
            return (parts[0].Substring(0, 1) + parts[parts.Length - 1].Substring(0, 1)).ToUpperInvariant();
        }

        public static string FirstName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "";
            return name.Trim().Split(' ')[0];
        }

        public static string Date(object value, string format)
        {
            if (value == null || value == DBNull.Value) return "-";
            return Convert.ToDateTime(value).ToString(format, CultureInfo.InvariantCulture);
        }

        public static string Money(object value)
        {
            decimal d = (value == null || value == DBNull.Value) ? 0m : Convert.ToDecimal(value);
            return "₹" + d.ToString("N0", CultureInfo.GetCultureInfo("en-IN"));
        }

        // CSS width ke liye: hamesha "." wala decimal (culture se bachne ke liye)
        public static string Pct(double value)
        {
            if (value < 0) value = 0;
            if (value > 100) value = 100;
            return value.ToString("0.#", CultureInfo.InvariantCulture);
        }

        public static string ComplaintStatusCss(string status)
        {
            if (status == "Resolved") return "resolved";
            if (status == "In Progress") return "progress";
            return "pending";
        }

        public static string NoticeTagCss(string category)
        {
            switch (category)
            {
                case "Important": return "important";
                case "Maintenance": return "maintenance";
                case "Events": return "events";
                default: return "general";
            }
        }

        public static string TimeAgo(DateTime dt)
        {
            TimeSpan span = DateTime.Now - dt;
            if (span.TotalMinutes < 1) return "Just now";
            if (span.TotalMinutes < 60) return (int)span.TotalMinutes + "m ago";
            if (span.TotalHours < 24) return (int)span.TotalHours + "h ago";
            if (span.TotalDays < 2) return "Yesterday";
            if (span.TotalDays < 7) return (int)span.TotalDays + " days ago";
            return dt.ToString("MMM dd", CultureInfo.InvariantCulture);
        }

        // Sirf aaj ke mess ke liye: abhi kaunsa meal chal raha hai
        public static string CurrentMeal()
        {
            int h = DateTime.Now.Hour;
            if (h < 11) return "Breakfast";
            if (h < 16) return "Lunch";
            return "Dinner";
        }
    }
}
