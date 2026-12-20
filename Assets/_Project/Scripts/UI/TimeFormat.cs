using System;
using System.Globalization;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public static class TimeFormat
    {
        private static TimeSpan GetTimeSpan(float seconds)
        {
            if (seconds < TimeSpan.MinValue.TotalSeconds)
            {
                return TimeSpan.MinValue;
            }

            if (seconds > TimeSpan.MaxValue.TotalSeconds)
            {
                return TimeSpan.MaxValue;
            }

            return TimeSpan.FromSeconds(seconds); ;
        }

        private static string GetDaysText(int days, bool abbreviated, bool omitNumber)
        {
            return abbreviated ? $"{{0}}d|~{days}" : days > 1 ? $"{{0}} days|~{days}" : omitNumber ? "day" : "1 day";
        }

        private static string GetHoursText(int hours, bool abbreviated, bool omitNumber)
        {
            return abbreviated ? $"{{0}}h|~{hours}" : hours > 1 ? $"{{0}} hours|~{hours}" : omitNumber ? "hour" : "1 hour";
        }

        private static string GetMinutesText(int minutes, bool abbreviated, bool omitNumber)
        {
            return abbreviated ? $"{{0}}m|~{minutes}" : minutes > 1 ? $"{{0}} minutes|~{minutes}" : omitNumber ? "minute" : "1 minute";
        }

        private static string GetSecondsText(int seconds, bool abbreviated, bool omitNumber)
        {
            return abbreviated ? $"{{0}}s|~{seconds}" : seconds > 1 ? $"{{0}} seconds|~{seconds}" : omitNumber ? "second" : "1 second";
        }

        private static string GetFractionalSecondsText(double totalSeconds, bool abbreviated, ushort decimalPoints = 1)
        {
            var mul = Mathf.Pow(10, decimalPoints);
            var seconds = Mathf.Ceil((float)totalSeconds * mul) / mul;
            return abbreviated ? $"{{0}}s|~{seconds.ToString($"F{decimalPoints}", CultureInfo.InvariantCulture)}" : $"{{0}} seconds|~{seconds.ToString($"F{decimalPoints}", CultureInfo.InvariantCulture)}";
        }

        public static string Long(float seconds, bool abbreviated = false, ushort decimalPoints = 1)
        {
            var timeSpan = GetTimeSpan(seconds);

            if (timeSpan.Days >= 1)
            {
                return $"{{0}}{{1}}{{2}}|~{GetDaysText(timeSpan.Days, abbreviated, false)}|~{(timeSpan.Hours > 0 ? $" {{0}}|~{GetHoursText(timeSpan.Hours, abbreviated, false)}" : "")}|~{(timeSpan.Minutes > 0 ? $" {{0}}|~{GetMinutesText(timeSpan.Minutes, abbreviated, false)}" : "")}";
            }

            if (timeSpan.Hours >= 1)
            {
                return $"{{0}}{{1}}{{2}}|~{GetHoursText(timeSpan.Hours, abbreviated, false)}|~{(timeSpan.Minutes > 0 ? $" {{0}}|~{GetMinutesText(timeSpan.Minutes, abbreviated, false)}" : "")}|~{(timeSpan.Seconds > 0 ? $" {{0}}|~{GetSecondsText(timeSpan.Seconds, abbreviated, false)}" : "")}";
            }

            if (timeSpan.Minutes >= 1)
            {
                return $"{{0}}{{1}}|~{GetMinutesText(timeSpan.Minutes, abbreviated, false)}|~{(timeSpan.Seconds > 0 ? $" {{0}}|~{GetSecondsText(timeSpan.Seconds, abbreviated, false)}" : "")}";
            }

            if (timeSpan.Seconds >= 10)
            {
                return GetSecondsText(timeSpan.Seconds, abbreviated, false);
            }

            return GetFractionalSecondsText(timeSpan.TotalSeconds, abbreviated, decimalPoints);
        }

        public static string Medium(float seconds, bool abbreviated = true, ushort decimalPoints = 1)
        {
            var timeSpan = GetTimeSpan(seconds);

            if (timeSpan.Days >= 1)
            {
                return $"{{0}} {{1}}|~{GetDaysText(timeSpan.Days, abbreviated, false)}|~{GetHoursText(timeSpan.Hours, abbreviated, false)}";
            }

            if (timeSpan.Hours >= 1)
            {
                return $"{{0}} {{1}}|~{GetHoursText(timeSpan.Hours, abbreviated, false)}|~{GetMinutesText(timeSpan.Minutes, abbreviated, false)}";
            }

            if (timeSpan.Minutes >= 1)
            {
                return $"{{0}} {{1}}|~{GetMinutesText(timeSpan.Minutes, abbreviated, false)}|~{GetSecondsText(timeSpan.Seconds, abbreviated, false)}";
            }

            if (timeSpan.Seconds >= 10)
            {
                return GetSecondsText(timeSpan.Seconds, abbreviated, false);
            }

            return GetFractionalSecondsText(timeSpan.TotalSeconds, abbreviated, decimalPoints);
        }

        public static string Short(float seconds, bool abbreviated = true, bool omitNumber = false, ushort decimalPoints = 1)
        {
            var timeSpan = GetTimeSpan(seconds);

            if (timeSpan.Days >= 1)
            {
                var rounding = timeSpan.Hours > 0 || timeSpan.Minutes > 0 || timeSpan.Seconds > 0;
                return GetDaysText(timeSpan.Days + (rounding ? 1 : 0), abbreviated, omitNumber);
            }

            if (timeSpan.Hours >= 1)
            {
                var rounding = timeSpan.Minutes > 0 || timeSpan.Seconds > 0;
                return GetHoursText(timeSpan.Hours + (rounding ? 1 : 0), abbreviated, omitNumber);
            }

            if (timeSpan.Minutes >= 1)
            {
                var rounding = timeSpan.Seconds > 0;
                return GetMinutesText(timeSpan.Minutes + (rounding ? 1 : 0), abbreviated, omitNumber);
            }

            if (timeSpan.Seconds >= 10)
            {
                return GetSecondsText(timeSpan.Seconds, abbreviated, omitNumber);
            }

            return GetFractionalSecondsText(timeSpan.TotalSeconds, abbreviated, decimalPoints);
        }

        public static string Numeric(float seconds)
        {
            var timeSpan = GetTimeSpan(seconds);

            if (timeSpan.Days > 0)
            {
                return $"{{0}}:{{1}}:{{2}}:{{3}}|~{timeSpan.Days:D2}|~{timeSpan.Hours:D2}|~{timeSpan.Minutes:D2}|~{timeSpan.Seconds:D2}";
            }

            if (timeSpan.Hours > 0)
            {
                return $"{{0}}:{{1}}:{{2}}|~{timeSpan.Hours:D2}|~{timeSpan.Minutes:D2}|~{timeSpan.Seconds:D2}";
            }

            return $"{{0}}:{{1}}|~{timeSpan.Minutes:D2}|~{timeSpan.Seconds:D2}";
        }

        public static string DateTime(DateTime dateTime)
        {
            var timeFormat = DateTimeFormatInfo.CurrentInfo.ShortTimePattern.Contains("tt") ? "h:mm tt" : "HH:mm";

            var now = System.DateTime.Now;
            if (dateTime.Date == now.Date)
            {
                return dateTime.ToString(timeFormat);
            }
            if (dateTime.Year == now.Year)
            {
                return dateTime.ToString($"MM-dd {timeFormat}");
            }

            return dateTime.ToString($"MM-dd-yyyy {timeFormat}");
        }

        public static string Date(DateTime dateTime)
        {
            var now = System.DateTime.Today;
            if (dateTime.Year < now.Year)
            {
                return dateTime.ToString("MMMM dd, YYYY");
            }
            var deltaDays = (now - dateTime.Date).Days;
            return deltaDays switch
            {
                < 1 => "Today",
                < 2 => "Yesterday",
                _ => dateTime.ToString("MMMM dd")
            };
        }
    }
}