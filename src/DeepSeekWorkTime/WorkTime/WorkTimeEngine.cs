using System;
using System.Globalization;

namespace DeepSeekWorkTime.WorkTime
{
    /// <summary>
    /// Чистый расчёт Дешёвого/Дорогого времени, Следующего переключения и обратного отсчёта.
    /// </summary>
    public static class WorkTimeEngine
    {
        private static readonly TimeSpan FirstExpensiveStart = TimeSpan.FromHours(1);
        private static readonly TimeSpan FirstExpensiveEnd = TimeSpan.FromHours(4);
        private static readonly TimeSpan SecondExpensiveStart = TimeSpan.FromHours(6);
        private static readonly TimeSpan SecondExpensiveEnd = TimeSpan.FromHours(10);
        private const long SecondsPerDay = 24 * 60 * 60;
        private const int MaximumSearchDays = 3660;

        public static WorkTimeState Calculate(
            DateTimeOffset utcNow,
            HolidayCalendar holidays,
            TimeZoneInfo localTimeZone)
        {
            if (holidays == null)
            {
                throw new ArgumentNullException("holidays");
            }

            if (localTimeZone == null)
            {
                throw new ArgumentNullException("localTimeZone");
            }

            DateTimeOffset utc = utcNow.ToUniversalTime();
            DateTime utcDateTime = utc.UtcDateTime;
            TariffPeriod period = IsExpensiveTime(utcDateTime, holidays)
                ? TariffPeriod.ExpensiveTime
                : TariffPeriod.CheapTime;
            DateTimeOffset nextSwitchUtc = FindNextSwitch(utc, period, holidays);
            long countdownSeconds = CountWholeSecondsCeiling(nextSwitchUtc - utc);
            bool isCheapTime = period == TariffPeriod.CheapTime;

            return new WorkTimeState(
                period,
                nextSwitchUtc,
                countdownSeconds,
                TimeZoneInfo.ConvertTime(utc, localTimeZone).ToString("HH:mm:ss", CultureInfo.InvariantCulture),
                "местное",
                isCheapTime ? "ДЕШЁВОЕ ВРЕМЯ" : "ДОРОГОЕ ВРЕМЯ",
                isCheapTime ? "До дорогого времени:" : "До дешёвого времени:",
                FormatCountdown(countdownSeconds));
        }

        private static bool IsExpensiveTime(DateTime utcDateTime, HolidayCalendar holidays)
        {
            if (utcDateTime.DayOfWeek == DayOfWeek.Saturday ||
                utcDateTime.DayOfWeek == DayOfWeek.Sunday)
            {
                return false;
            }

            if (holidays.IsHoliday(utcDateTime.Date))
            {
                return false;
            }

            TimeSpan timeOfDay = utcDateTime.TimeOfDay;
            return (timeOfDay >= FirstExpensiveStart && timeOfDay < FirstExpensiveEnd) ||
                   (timeOfDay >= SecondExpensiveStart && timeOfDay < SecondExpensiveEnd);
        }

        private static bool IsExpensiveWeekday(DateTime utcDate, HolidayCalendar holidays)
        {
            if (utcDate.DayOfWeek == DayOfWeek.Saturday ||
                utcDate.DayOfWeek == DayOfWeek.Sunday)
            {
                return false;
            }

            return !holidays.IsHoliday(utcDate);
        }

        private static DateTimeOffset FindNextSwitch(
            DateTimeOffset utc,
            TariffPeriod period,
            HolidayCalendar holidays)
        {
            DateTime utcDateTime = utc.UtcDateTime;

            if (period == TariffPeriod.ExpensiveTime)
            {
                DateTime end = utcDateTime.TimeOfDay < FirstExpensiveEnd
                    ? utcDateTime.Date.AddHours(4)
                    : utcDateTime.Date.AddHours(10);
                return new DateTimeOffset(end, TimeSpan.Zero);
            }

            DateTime date = utcDateTime.Date;
            for (int dayOffset = 0; dayOffset < MaximumSearchDays; dayOffset++)
            {
                if (IsExpensiveWeekday(date, holidays))
                {
                    DateTime firstStart = date.AddHours(1);
                    if (firstStart > utcDateTime)
                    {
                        return new DateTimeOffset(firstStart, TimeSpan.Zero);
                    }

                    DateTime secondStart = date.AddHours(6);
                    if (secondStart > utcDateTime)
                    {
                        return new DateTimeOffset(secondStart, TimeSpan.Zero);
                    }
                }

                date = date.AddDays(1);
            }

            throw new InvalidOperationException("Не удалось найти Следующее переключение.");
        }

        private static long CountWholeSecondsCeiling(TimeSpan remaining)
        {
            if (remaining.Ticks <= 0)
            {
                throw new InvalidOperationException("Следующее переключение должно быть в будущем.");
            }

            return (remaining.Ticks + TimeSpan.TicksPerSecond - 1) / TimeSpan.TicksPerSecond;
        }

        private static string FormatCountdown(long totalSeconds)
        {
            if (totalSeconds >= SecondsPerDay)
            {
                long days = totalSeconds / SecondsPerDay;
                long secondsWithinDay = totalSeconds % SecondsPerDay;
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} д {1:00}:{2:00}:{3:00}",
                    days,
                    secondsWithinDay / 3600,
                    (secondsWithinDay % 3600) / 60,
                    secondsWithinDay % 60);
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "{0:00}:{1:00}:{2:00}",
                totalSeconds / 3600,
                (totalSeconds % 3600) / 60,
                totalSeconds % 60);
        }
    }
}
