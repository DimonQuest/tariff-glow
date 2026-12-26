using System;
using System.Collections.Generic;

namespace DeepSeekWorkTime.WorkTime
{
    /// <summary>
    /// Встроенный запасной список Государственных праздников Китая на 2026–2027 годы.
    /// Источник: https://github.com/NateScarlet/holiday-cn (MIT), данные получены из
    /// официальных постановлений Правительства КНР:
    /// 2026 — https://www.gov.cn/zhengce/zhengceku/202511/content_7047091.htm;
    /// 2027 — https://www.gov.cn/zhengce/zhengceku/202611/content_7085102.htm.
    /// Хранятся только дни, помеченные в источнике как нерабочие (isOffDay = true).
    /// </summary>
    public static class ChinaHolidayData
    {
        private static readonly DateTime[] OffDays2026 = new DateTime[]
        {
            new DateTime(2026, 1, 1), new DateTime(2026, 1, 2), new DateTime(2026, 1, 3),
            new DateTime(2026, 2, 15), new DateTime(2026, 2, 16), new DateTime(2026, 2, 17),
            new DateTime(2026, 2, 18), new DateTime(2026, 2, 19), new DateTime(2026, 2, 20),
            new DateTime(2026, 2, 21), new DateTime(2026, 2, 22), new DateTime(2026, 2, 23),
            new DateTime(2026, 4, 4), new DateTime(2026, 4, 5), new DateTime(2026, 4, 6),
            new DateTime(2026, 5, 1), new DateTime(2026, 5, 2), new DateTime(2026, 5, 3),
            new DateTime(2026, 5, 4), new DateTime(2026, 5, 5),
            new DateTime(2026, 6, 19), new DateTime(2026, 6, 20), new DateTime(2026, 6, 21),
            new DateTime(2026, 9, 25), new DateTime(2026, 9, 26), new DateTime(2026, 9, 27),
            new DateTime(2026, 10, 1), new DateTime(2026, 10, 2), new DateTime(2026, 10, 3),
            new DateTime(2026, 10, 4), new DateTime(2026, 10, 5), new DateTime(2026, 10, 6),
            new DateTime(2026, 10, 7)
        };

        private static readonly DateTime[] OffDays2027 = new DateTime[]
        {
            new DateTime(2027, 1, 1), new DateTime(2027, 1, 2), new DateTime(2027, 1, 3),
            new DateTime(2027, 2, 5), new DateTime(2027, 2, 6), new DateTime(2027, 2, 7),
            new DateTime(2027, 2, 8), new DateTime(2027, 2, 9), new DateTime(2027, 2, 10),
            new DateTime(2027, 2, 11), new DateTime(2027, 2, 12), new DateTime(2027, 2, 13),
            new DateTime(2027, 4, 3), new DateTime(2027, 4, 4), new DateTime(2027, 4, 5),
            new DateTime(2027, 5, 1), new DateTime(2027, 5, 2), new DateTime(2027, 5, 3),
            new DateTime(2027, 5, 4), new DateTime(2027, 5, 5),
            new DateTime(2027, 6, 9),
            new DateTime(2027, 9, 15),
            new DateTime(2027, 10, 1), new DateTime(2027, 10, 2), new DateTime(2027, 10, 3),
            new DateTime(2027, 10, 4), new DateTime(2027, 10, 5), new DateTime(2027, 10, 6),
            new DateTime(2027, 10, 7)
        };

        private static readonly Dictionary<int, HolidayCalendar> Calendars = CreateCalendars();

        public static HolidayCalendar GetYear(int year)
        {
            HolidayCalendar calendar;
            return Calendars.TryGetValue(year, out calendar) ? calendar : HolidayCalendar.Empty;
        }

        public static bool HasYear(int year)
        {
            return Calendars.ContainsKey(year);
        }

        private static Dictionary<int, HolidayCalendar> CreateCalendars()
        {
            Dictionary<int, HolidayCalendar> calendars = new Dictionary<int, HolidayCalendar>();
            calendars.Add(2026, new HolidayCalendar(OffDays2026));
            calendars.Add(2027, new HolidayCalendar(OffDays2027));
            return calendars;
        }
    }
}
