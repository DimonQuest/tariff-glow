using System;
using System.Collections.Generic;
using DeepSeekWorkTime.WorkTime;

namespace DeepSeekWorkTime.Tests
{
    internal static class HolidayJsonParserTests
    {
        public static void Register(List<TestCase> tests)
        {
            tests.Add(new TestCase(
                "Разбор фикстур 2026–2027 даёт встроенный список только из isOffDay = true",
                FixturesMatchEmbeddedOffDays));
            tests.Add(new TestCase(
                "Разбор JSON отклоняет битый JSON, неполные поля и чужой год",
                RejectsBrokenAndIncompleteJson));
        }

        private static void FixturesMatchEmbeddedOffDays()
        {
            foreach (int year in new int[] { 2026, 2027 })
            {
                string json = TestFiles.ReadFixture(year + ".json");
                HolidayCalendar parsed = HolidayJsonParser.Parse(json, year);
                HolidayCalendar embedded = ChinaHolidayData.GetYear(year);

                DateTime day = new DateTime(year, 1, 1);
                DateTime end = new DateTime(year + 1, 1, 1);
                int parsedCount = 0;
                int embeddedCount = 0;
                while (day < end)
                {
                    bool parsedHoliday = parsed.IsHoliday(day);
                    bool embeddedHoliday = embedded.IsHoliday(day);
                    TestAssert.Equal(
                        embeddedHoliday,
                        parsedHoliday,
                        "Государственный праздник Китая " + day.ToString("yyyy-MM-dd") + " в фикстуре и встроенном списке");
                    if (parsedHoliday)
                    {
                        parsedCount++;
                    }

                    if (embeddedHoliday)
                    {
                        embeddedCount++;
                    }

                    day = day.AddDays(1);
                }

                TestAssert.Equal(
                    embeddedCount,
                    parsedCount,
                    "Количество нерабочих дней " + year + " года");
            }

            HolidayCalendar calendar2026 = HolidayJsonParser.Parse(TestFiles.ReadFixture("2026.json"), 2026);
            TestAssert.True(calendar2026.IsHoliday(new DateTime(2026, 2, 17)), "Государственный праздник Китая в будний день 17.02.2026");
            TestAssert.True(!calendar2026.IsHoliday(new DateTime(2026, 1, 4)), "Перенесённый рабочий день 04.01.2026 игнорируется");

            HolidayCalendar calendar2027 = HolidayJsonParser.Parse(TestFiles.ReadFixture("2027.json"), 2027);
            TestAssert.True(calendar2027.IsHoliday(new DateTime(2027, 2, 8)), "Государственный праздник Китая в будний день 08.02.2027");
            TestAssert.True(!calendar2027.IsHoliday(new DateTime(2027, 2, 14)), "Перенесённый рабочий день 14.02.2027 игнорируется");
        }

        private static void RejectsBrokenAndIncompleteJson()
        {
            TestAssert.Throws<HolidayJsonException>(
                delegate { HolidayJsonParser.Parse("{\"year\":2026,\"days\":[", 2026); },
                "Обрезанный JSON");
            TestAssert.Throws<HolidayJsonException>(
                delegate { HolidayJsonParser.Parse(string.Empty, 2026); },
                "Пустой ответ");
            TestAssert.Throws<HolidayJsonException>(
                delegate { HolidayJsonParser.Parse("[]", 2026); },
                "Корень не объект");
            TestAssert.Throws<HolidayJsonException>(
                delegate { HolidayJsonParser.Parse("{\"year\":2026}", 2026); },
                "Нет поля days");
            TestAssert.Throws<HolidayJsonException>(
                delegate { HolidayJsonParser.Parse("{\"year\":2026,\"days\":[{\"date\":\"2026-01-01\"}]}", 2026); },
                "У дня нет isOffDay");
            TestAssert.Throws<HolidayJsonException>(
                delegate { HolidayJsonParser.Parse("{\"year\":2026,\"days\":[{\"isOffDay\":true}]}", 2026); },
                "У дня нет date");
            TestAssert.Throws<HolidayJsonException>(
                delegate { HolidayJsonParser.Parse("{\"year\":2026,\"days\":[{\"date\":\"01.01.2026\",\"isOffDay\":true}]}", 2026); },
                "Неверный формат date");
            TestAssert.Throws<HolidayJsonException>(
                delegate { HolidayJsonParser.Parse("{\"year\":2026,\"days\":[{\"date\":\"2026-01-01\",\"isOffDay\":\"true\"}]}", 2026); },
                "isOffDay не логическое значение");
            TestAssert.Throws<HolidayJsonException>(
                delegate { HolidayJsonParser.Parse("{\"year\":2027,\"days\":[]}", 2026); },
                "Год в ответе не совпадает с запрошенным");
        }
    }
}
