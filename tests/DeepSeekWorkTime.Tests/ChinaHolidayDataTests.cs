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
            HolidayCalendar calendar2026 = ChinaHolidayData.GetYear(2026);
            HolidayCalendar calendar2027 = ChinaHolidayData.GetYear(2027);

            TestAssert.True(calendar2026.IsHoliday(new DateTime(2026, 1, 1)), "01.01.2026 — Государственный праздник Китая");
            TestAssert.True(calendar2026.IsHoliday(new DateTime(2026, 2, 17)), "17.02.2026 — Государственный праздник Китая");
            TestAssert.True(calendar2026.IsHoliday(new DateTime(2026, 10, 1)), "01.10.2026 — Государственный праздник Китая");
            TestAssert.True(calendar2027.IsHoliday(new DateTime(2027, 2, 8)), "08.02.2027 — Государственный праздник Китая");
            TestAssert.True(calendar2027.IsHoliday(new DateTime(2027, 10, 7)), "07.10.2027 — Государственный праздник Китая");

            TestAssert.True(!calendar2026.IsHoliday(new DateTime(2026, 1, 4)), "04.01.2026 — перенесённый рабочий день, а не Государственный праздник Китая");
            TestAssert.True(!calendar2026.IsHoliday(new DateTime(2026, 2, 14)), "14.02.2026 — перенесённый рабочий день, а не Государственный праздник Китая");
            TestAssert.True(!calendar2027.IsHoliday(new DateTime(2027, 2, 14)), "14.02.2027 — перенесённый рабочий день, а не Государственный праздник Китая");
            TestAssert.True(!calendar2027.IsHoliday(new DateTime(2027, 10, 9)), "09.10.2027 — перенесённый рабочий день, а не Государственный праздник Китая");

            TestAssert.True(!ChinaHolidayData.GetYear(2028).IsHoliday(new DateTime(2028, 1, 1)), "2028 год не входит во встроенный список");
            TestAssert.True(ChinaHolidayData.HasYear(2026), "2026 год есть во встроенном списке");
            TestAssert.True(ChinaHolidayData.HasYear(2027), "2027 год есть во встроенном списке");
            TestAssert.True(!ChinaHolidayData.HasYear(2028), "2028 года нет во встроенном списке");

            TestAssert.Equal(33, CountHolidays(calendar2026, 2026), "Количество нерабочих дней 2026 года");
            TestAssert.Equal(29, CountHolidays(calendar2027, 2027), "Количество нерабочих дней 2027 года");
            TestAssert.Equal(0, CountHolidays(ChinaHolidayData.GetYear(2025), 2025), "Для года вне встроенного списка дней нет");
        }

        private static int CountHolidays(HolidayCalendar calendar, int year)
        {
            int count = 0;
            DateTime day = new DateTime(year, 1, 1);
            DateTime end = new DateTime(year + 1, 1, 1);
            while (day < end)
            {
                if (calendar.IsHoliday(day))
                {
                    count++;
                }

                day = day.AddDays(1);
            }

            return count;
        }
    }
}
