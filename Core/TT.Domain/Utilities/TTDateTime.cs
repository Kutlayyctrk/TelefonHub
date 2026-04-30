using System;

namespace TT.Domain.Utilities
{
    public static class TTDateTime
    {
        // Turkey Standard Time (UTC+3) does not use DST since 2016.
        private static readonly TimeZoneInfo TurkeyTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Turkey Standard Time");

        /// <summary>
        /// Returns the current date and time in Turkey (UTC+3).
        /// </summary>
        public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TurkeyTimeZone);

        /// <summary>
        /// Returns the current date in Turkey (UTC+3).
        /// </summary>
        public static DateTime Today => Now.Date;

        /// <summary>
        /// Converts a UTC DateTime to Turkey time.
        /// </summary>
        public static DateTime ToTurkishTime(this DateTime dateTime)
        {
            if (dateTime.Kind == DateTimeKind.Local)
                return dateTime; // Already local or converted

            var utcDate = dateTime.Kind == DateTimeKind.Unspecified 
                ? DateTime.SpecifyKind(dateTime, DateTimeKind.Utc) 
                : dateTime;

            return TimeZoneInfo.ConvertTimeFromUtc(utcDate, TurkeyTimeZone);
        }
    }
}
