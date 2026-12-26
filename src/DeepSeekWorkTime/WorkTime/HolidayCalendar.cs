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
    }
}
