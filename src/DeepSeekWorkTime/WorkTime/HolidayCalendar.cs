using System;
using System.Collections.Generic;

namespace DeepSeekWorkTime.WorkTime
{
    /// <summary>
    /// Календарь Государственных праздников Китая. Хранит только даты (UTC-дата дня).
    /// </summary>
    public sealed class HolidayCalendar
    {
        private static readonly HolidayCalendar EmptyCalendar = new HolidayCalendar(new DateTime[0]);

        private readonly HashSet<DateTime> _dates;

        public static HolidayCalendar Empty
        {
            get { return EmptyCalendar; }
        }

        public HolidayCalendar(IEnumerable<DateTime> dates)
        {
            if (dates == null)
            {
                throw new ArgumentNullException("dates");
            }

            _dates = new HashSet<DateTime>();
            foreach (DateTime date in dates)
            {
                _dates.Add(date.Date);
            }
        }

        public bool IsHoliday(DateTime utcDate)
        {
            return _dates.Contains(utcDate.Date);
        }

        public static HolidayCalendar Combine(IEnumerable<HolidayCalendar> calendars)
        {
            if (calendars == null)
            {
                throw new ArgumentNullException("calendars");
            }

            HashSet<DateTime> dates = new HashSet<DateTime>();
            foreach (HolidayCalendar calendar in calendars)
            {
                if (calendar == null)
                {
                    continue;
                }

                foreach (DateTime date in calendar._dates)
                {
                    dates.Add(date);
                }
            }

            return dates.Count == 0 ? EmptyCalendar : new HolidayCalendar(dates);
        }
    }
}
