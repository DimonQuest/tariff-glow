using System;
using System.Collections.Generic;
using DeepSeekWorkTime.WorkTime;

namespace DeepSeekWorkTime.Tests
{
    internal static class ChinaHolidayDataTests
    {
        public static void Register(List<TestCase> tests)
        {
            tests.Add(new TestCase(
                "Встроенный список Государственных праздников Китая покрывает 2026–2027 годы только нерабочими днями",
                EmbeddedListContainsOfficialOffDaysOnly));
        }

        private static void EmbeddedListContainsOfficialOffDaysOnly()
        {
            HolidayCalendar calendar = ChinaHolidayData.GetCalendar();

            TestAssert.True(calendar.IsHoliday(new DateTime(2026, 1, 1)), "01.01.2026 — Государственный праздник Китая");
            TestAssert.True(calendar.IsHoliday(new DateTime(2026, 2, 17)), "17.02.2026 — Государственный праздник Китая");
            TestAssert.True(calendar.IsHoliday(new DateTime(2026, 10, 1)), "01.10.2026 — Государственный праздник Китая");
            TestAssert.True(calendar.IsHoliday(new DateTime(2027, 2, 8)), "08.02.2027 — Государственный праздник Китая");
            TestAssert.True(calendar.IsHoliday(new DateTime(2027, 10, 7)), "07.10.2027 — Государственный праздник Китая");

            TestAssert.True(!calendar.IsHoliday(new DateTime(2026, 1, 4)), "04.01.2026 — перенесённый рабочий день, а не праздник");
            TestAssert.True(!calendar.IsHoliday(new DateTime(2026, 2, 14)), "14.02.2026 — перенесённый рабочий день, а не праздник");
            TestAssert.True(!calendar.IsHoliday(new DateTime(2027, 2, 14)), "14.02.2027 — перенесённый рабочий день, а не праздник");
            TestAssert.True(!calendar.IsHoliday(new DateTime(2027, 10, 9)), "09.10.2027 — перенесённый рабочий день, а не праздник");

            TestAssert.True(!calendar.IsHoliday(new DateTime(2028, 1, 1)), "2028 год не входит во встроенный список");

            TestAssert.Equal(33, ChinaHolidayData.GetOffDays(2026).Length, "Количество нерабочих дней 2026 года");
            TestAssert.Equal(29, ChinaHolidayData.GetOffDays(2027).Length, "Количество нерабочих дней 2027 года");
            TestAssert.Equal(0, ChinaHolidayData.GetOffDays(2025).Length, "Для года вне встроенного списка дней нет");
        }
    }
}
