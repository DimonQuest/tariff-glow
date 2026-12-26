using System;
using System.Globalization;

namespace DeepSeekWorkTime.WorkTime
{
    /// <summary>
    /// Чистый расчёт Дешёвого/Дорогого времени, Следующего переключения и обратного отсчёта.
    /// </summary>
    public static class WorkTimeEngine
    {
        private const long SecondsPerDay = 24 * 60 * 60;
        private const int MaximumSearchDays = 3660;

        private static readonly ExpensiveInterval[] ExpensiveIntervals = new ExpensiveInterval[]
        {
            new ExpensiveInterval(TimeSpan.FromHours(1), TimeSpan.FromHours(4)),
            new ExpensiveInterval(TimeSpan.FromHours(6), TimeSpan.FromHours(10))
        };

        public static WorkTimeState Calculate(
            DateTimeOffset utcNow,
            HolidayCalendar holidays,
            TimeZoneInfo localTimeZone)
        {
            return Calculate(utcNow, holidays, localTimeZone, ClockDisplayMode.Local);
        }

        public static WorkTimeState Calculate(
            DateTimeOffset utcNow,
            HolidayCalendar holidays,
            TimeZoneInfo localTimeZone,
            ClockDisplayMode displayMode)
        {
            if (holidays == null)
            {
                throw new ArgumentNullException("holidays");
            }

            if (localTimeZone == null)
            {
                throw new ArgumentNullException("localTimeZone");
            }

            if (displayMode != ClockDisplayMode.Local && displayMode != ClockDisplayMode.Utc)
            {
                throw new ArgumentOutOfRangeException("displayMode");
            }

            DateTimeOffset utc = utcNow.ToUniversalTime();
            DateTime utcDateTime = utc.UtcDateTime;
            TariffPeriod period = IsExpensiveTime(utcDateTime, holidays)
                ? TariffPeriod.ExpensiveTime
                : TariffPeriod.CheapTime;
            DateTimeOffset nextSwitchUtc = FindNextSwitch(utc, period, holidays);
            long countdownSeconds = CountWholeSecondsCeiling(nextSwitchUtc - utc);
            bool isCheapTime = period == TariffPeriod.CheapTime;
            DateTimeOffset displayed = displayMode == ClockDisplayMode.Utc
                ? utc
                : TimeZoneInfo.ConvertTime(utc, localTimeZone);

            return new WorkTimeState(
                period,
                nextSwitchUtc,
                countdownSeconds,
                displayed.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
                displayMode == ClockDisplayMode.Utc ? "UTC" : "местное",
                isCheapTime ? "ДЕШЁВОЕ ВРЕМЯ" : "ДОРОГОЕ ВРЕМЯ",
                isCheapTime ? "До дорогого времени:" : "До дешёвого времени:",
                FormatCountdown(countdownSeconds));
        }

        private static bool IsExpensiveTime(DateTime utcDateTime, HolidayCalendar holidays)
        {
            if (!IsExpensiveWeekday(utcDateTime.Date, holidays))
            {
                return false;
            }

            TimeSpan timeOfDay = utcDateTime.TimeOfDay;
            foreach (ExpensiveInterval interval in ExpensiveIntervals)
            {
                if (timeOfDay >= interval.Start && timeOfDay < interval.End)
                {
                    return true;
                }
            }

            return false;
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
                TimeSpan timeOfDay = utcDateTime.TimeOfDay;
                foreach (ExpensiveInterval interval in ExpensiveIntervals)
                {
                    if (timeOfDay >= interval.Start && timeOfDay < interval.End)
                    {
                        return new DateTimeOffset(utcDateTime.Date.Add(interval.End), TimeSpan.Zero);
                    }
                }

                throw new InvalidOperationException("Текущий момент не попадает в интервал Дорогого времени.");
            }

            DateTime date = utcDateTime.Date;
            for (int dayOffset = 0; dayOffset < MaximumSearchDays; dayOffset++)
            {
                if (IsExpensiveWeekday(date, holidays))
                {
                    foreach (ExpensiveInterval interval in ExpensiveIntervals)
                    {
                        DateTime start = date.Add(interval.Start);
                        if (start > utcDateTime)
                        {
                            return new DateTimeOffset(start, TimeSpan.Zero);
                        }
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
            long days = totalSeconds / SecondsPerDay;
            long secondsWithinDay = totalSeconds % SecondsPerDay;
            long hours = secondsWithinDay / 3600;
            long minutes = (secondsWithinDay % 3600) / 60;
            long seconds = secondsWithinDay % 60;

            if (days > 0)
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} д {1:00}:{2:00}:{3:00}",
                    days,
                    hours,
                    minutes,
                    seconds);
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "{0:00}:{1:00}:{2:00}",
                hours,
                minutes,
                seconds);
        }

        private sealed class ExpensiveInterval
        {
            public TimeSpan Start { get; private set; }
            public TimeSpan End { get; private set; }

            public ExpensiveInterval(TimeSpan start, TimeSpan end)
            {
                Start = start;
                End = end;
            }
        }
    }
}
