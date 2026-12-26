using System;
using System.Collections.Generic;
using DeepSeekWorkTime.WorkTime;

namespace DeepSeekWorkTime.Tests
{
    internal static class WorkTimeEngineTests
    {
        private const string CheapLabel = "ДЕШЁВОЕ ВРЕМЯ";
        private const string ExpensiveLabel = "ДОРОГОЕ ВРЕМЯ";
        private const string ToExpensiveLabel = "До дорогого времени:";
        private const string ToCheapLabel = "До дешёвого времени:";

        private static readonly TimeZoneInfo Moscow = TimeZoneInfo.CreateCustomTimeZone(
            "Europe/Moscow (test)",
            TimeSpan.FromHours(3),
            "Москва",
            "Москва");

        public static void Register(List<TestCase> tests)
        {
            tests.Add(new TestCase(
                "За секунду до 01:00 UTC в будний день идёт Дешёвое время",
                BeforeFirstExpensiveIntervalIsCheap));
            tests.Add(new TestCase(
                "В 01:00 UTC в будний день начинается Дорогое время",
                FirstExpensiveIntervalStartsAt0100));
            tests.Add(new TestCase(
                "Границы 01:00, 04:00, 06:00 и 10:00 UTC синхронно меняют состояние и отсчёт",
                PeriodBoundariesSwitchSynchronously));
            tests.Add(new TestCase(
                "Суббота и воскресенье целиком относятся к Дешёвому времени",
                WeekendsAreCheap));
            tests.Add(new TestCase(
                "После пятницы Следующее переключение наступает в понедельник",
                WeekendSkipsToMonday));
            tests.Add(new TestCase(
                "Обратный отсчёт округляется вверх; с 24 часов используется формат с днями",
                CountdownRoundsUpAndFormatsByDay));
            tests.Add(new TestCase(
                "Граница года не ломает выбор Следующего переключения",
                YearBoundaryIsHandled));
            tests.Add(new TestCase(
                "Государственный праздник Китая целиком относится к Дешёвому времени",
                HolidaysMakeWeekdaysCheap));
            tests.Add(new TestCase(
                "Государственные праздники Китая пропускаются при выборе Следующего переключения через Новый год",
                HolidaysAreSkippedAcrossNewYear));
            tests.Add(new TestCase(
                "Локальные часы используют системный часовой пояс, не влияя на период",
                LocalClockUsesLocalTimeZone));
            tests.Add(new TestCase(
                "До Следующего переключения отсчёт никогда не равен нулю",
                CountdownIsNeverZeroBeforeSwitch));
            tests.Add(new TestCase(
                "В режиме UTC часы показывают UTC и подпись UTC",
                UtcModeShowsUtcClockAndLabel));
            tests.Add(new TestCase(
                "Переключатель UTC меняет только часы и подпись зоны",
                UtcModeDoesNotChangePeriodOrCountdown));
            tests.Add(new TestCase(
                "Весенний фестиваль 2026 года: будни, приходящиеся на Государственные праздники Китая, относятся к Дешёвому времени, как и перенесённые выходные",
                SpringFestival2026UsesFixtureHolidays));
            tests.Add(new TestCase(
                "Весенний фестиваль 2027 года: будни, приходящиеся на Государственные праздники Китая, относятся к Дешёвому времени, как и перенесённые выходные",
                SpringFestival2027UsesFixtureHolidays));
            tests.Add(new TestCase(
                "Государственные праздники Китая 2026–2027 пропускаются при переходе через год",
                FixtureHolidaysSkipNewYear));
        }

        private static void BeforeFirstExpensiveIntervalIsCheap()
        {
            WorkTimeState state = At(2026, 12, 28, 0, 59, 59);

            TestAssert.Equal(TariffPeriod.CheapTime, state.Period, "Период");
            TestAssert.Equal(CheapLabel, state.PeriodLabel, "Бейдж");
            TestAssert.Equal(ToExpensiveLabel, state.CountdownLabel, "Подпись отсчёта");
            TestAssert.Equal("00:00:01", state.CountdownText, "Отсчёт");
            TestAssert.Equal(
                Utc(2026, 12, 28, 1, 0, 0),
                state.NextSwitchUtc,
                "Следующее переключение");
        }

        private static void FirstExpensiveIntervalStartsAt0100()
        {
            WorkTimeState state = At(2026, 12, 28, 1, 0, 0, localZone: Moscow);

            TestAssert.Equal(TariffPeriod.ExpensiveTime, state.Period, "Период");
            TestAssert.Equal(ExpensiveLabel, state.PeriodLabel, "Бейдж");
            TestAssert.Equal(ToCheapLabel, state.CountdownLabel, "Подпись отсчёта");
            TestAssert.Equal("03:00:00", state.CountdownText, "Отсчёт");
            TestAssert.Equal(
                Utc(2026, 12, 28, 4, 0, 0),
                state.NextSwitchUtc,
                "Следующее переключение");
            TestAssert.Equal("местное", state.ZoneLabel, "Подпись зоны");
            TestAssert.Equal("04:00:00", state.ClockText, "Местное время Москвы");
        }

        private static void PeriodBoundariesSwitchSynchronously()
        {
            List<BoundaryCase> cases = new List<BoundaryCase>();
            cases.Add(new BoundaryCase("00:00:00", 0, 0, 0, TariffPeriod.CheapTime, Utc(2026, 12, 28, 1, 0, 0), "01:00:00"));
            cases.Add(new BoundaryCase("00:59:59", 0, 59, 59, TariffPeriod.CheapTime, Utc(2026, 12, 28, 1, 0, 0), "00:00:01"));
            cases.Add(new BoundaryCase("01:00:00", 1, 0, 0, TariffPeriod.ExpensiveTime, Utc(2026, 12, 28, 4, 0, 0), "03:00:00"));
            cases.Add(new BoundaryCase("01:00:01", 1, 0, 1, TariffPeriod.ExpensiveTime, Utc(2026, 12, 28, 4, 0, 0), "02:59:59"));
            cases.Add(new BoundaryCase("03:59:59", 3, 59, 59, TariffPeriod.ExpensiveTime, Utc(2026, 12, 28, 4, 0, 0), "00:00:01"));
            cases.Add(new BoundaryCase("04:00:00", 4, 0, 0, TariffPeriod.CheapTime, Utc(2026, 12, 28, 6, 0, 0), "02:00:00"));
            cases.Add(new BoundaryCase("04:00:01", 4, 0, 1, TariffPeriod.CheapTime, Utc(2026, 12, 28, 6, 0, 0), "01:59:59"));
            cases.Add(new BoundaryCase("05:59:59", 5, 59, 59, TariffPeriod.CheapTime, Utc(2026, 12, 28, 6, 0, 0), "00:00:01"));
            cases.Add(new BoundaryCase("06:00:00", 6, 0, 0, TariffPeriod.ExpensiveTime, Utc(2026, 12, 28, 10, 0, 0), "04:00:00"));
            cases.Add(new BoundaryCase("06:00:01", 6, 0, 1, TariffPeriod.ExpensiveTime, Utc(2026, 12, 28, 10, 0, 0), "03:59:59"));
            cases.Add(new BoundaryCase("09:59:59", 9, 59, 59, TariffPeriod.ExpensiveTime, Utc(2026, 12, 28, 10, 0, 0), "00:00:01"));
            cases.Add(new BoundaryCase("10:00:00", 10, 0, 0, TariffPeriod.CheapTime, Utc(2026, 12, 29, 1, 0, 0), "15:00:00"));
            cases.Add(new BoundaryCase("10:00:01", 10, 0, 1, TariffPeriod.CheapTime, Utc(2026, 12, 29, 1, 0, 0), "14:59:59"));

            foreach (BoundaryCase item in cases)
            {
                WorkTimeState state = At(2026, 12, 28, item.Hour, item.Minute, item.Second);
                string context = "Момент " + item.Name + " UTC";

                string expectedPeriodLabel = item.Period == TariffPeriod.CheapTime ? CheapLabel : ExpensiveLabel;
                string expectedCountdownLabel = item.Period == TariffPeriod.CheapTime ? ToExpensiveLabel : ToCheapLabel;

                TestAssert.Equal(item.Period, state.Period, context + ": период");
                TestAssert.Equal(expectedPeriodLabel, state.PeriodLabel, context + ": бейдж");
                TestAssert.Equal(expectedCountdownLabel, state.CountdownLabel, context + ": подпись отсчёта");
                TestAssert.Equal(item.NextSwitch, state.NextSwitchUtc, context + ": Следующее переключение");
                TestAssert.Equal(item.CountdownText, state.CountdownText, context + ": отсчёт");
            }
        }

        private static void WeekendsAreCheap()
        {
            WorkTimeState saturdayNight = At(2026, 12, 26, 3, 0, 0);
            TestAssert.Equal(TariffPeriod.CheapTime, saturdayNight.Period, "Суббота 03:00 UTC");
            TestAssert.Equal(CheapLabel, saturdayNight.PeriodLabel, "Бейдж субботы");
            TestAssert.Equal(Utc(2026, 12, 28, 1, 0, 0), saturdayNight.NextSwitchUtc, "Следующее переключение субботы");
            TestAssert.Equal("1 д 22:00:00", saturdayNight.CountdownText, "Отсчёт субботы");

            WorkTimeState sundayMorning = At(2026, 12, 27, 7, 0, 0);
            TestAssert.Equal(TariffPeriod.CheapTime, sundayMorning.Period, "Воскресенье 07:00 UTC");
            TestAssert.Equal(Utc(2026, 12, 28, 1, 0, 0), sundayMorning.NextSwitchUtc, "Следующее переключение воскресенья");
            TestAssert.Equal("18:00:00", sundayMorning.CountdownText, "Отсчёт воскресенья");

            WorkTimeState fridayMorning = At(2026, 12, 25, 3, 0, 0);
            TestAssert.Equal(TariffPeriod.ExpensiveTime, fridayMorning.Period, "Пятница 03:00 UTC остаётся Дорогим временем");
            TestAssert.Equal(Utc(2026, 12, 25, 4, 0, 0), fridayMorning.NextSwitchUtc, "Конец утреннего интервала пятницы");
            TestAssert.Equal("01:00:00", fridayMorning.CountdownText, "Отсчёт пятницы до 04:00");
        }

        private static void WeekendSkipsToMonday()
        {
            WorkTimeState fridayAfternoon = At(2026, 12, 25, 10, 0, 0);
            TestAssert.Equal(TariffPeriod.CheapTime, fridayAfternoon.Period, "Пятница 10:00 UTC");
            TestAssert.Equal(Utc(2026, 12, 28, 1, 0, 0), fridayAfternoon.NextSwitchUtc, "Понедельник 01:00 UTC");
            TestAssert.Equal("2 д 15:00:00", fridayAfternoon.CountdownText, "Отсчёт через выходные");

            WorkTimeState saturdayBeforeTen = At(2026, 12, 26, 9, 59, 59);
            TestAssert.Equal(Utc(2026, 12, 28, 1, 0, 0), saturdayBeforeTen.NextSwitchUtc, "Суббота не создаёт переключение в 10:00");
            TestAssert.Equal("1 д 15:00:01", saturdayBeforeTen.CountdownText, "Отсчёт субботы до понедельника");
        }

        private static void CountdownRoundsUpAndFormatsByDay()
        {
            WorkTimeState halfwayBeforeFirstSwitch = At(2026, 12, 28, 0, 59, 59, 500);
            TestAssert.Equal(TariffPeriod.CheapTime, halfwayBeforeFirstSwitch.Period, "За полсекунды до 01:00 ещё Дешёвое время");
            TestAssert.Equal(1L, halfwayBeforeFirstSwitch.CountdownSeconds, "Полсекунды округляются вверх до секунды");
            TestAssert.Equal("00:00:01", halfwayBeforeFirstSwitch.CountdownText, "Отсчёт за полсекунды до переключения");

            WorkTimeState beforeFirstSwitchByTwo = At(2026, 12, 28, 0, 59, 58, 1);
            TestAssert.Equal(2L, beforeFirstSwitchByTwo.CountdownSeconds, "1,999 секунды округляются вверх до двух");
            TestAssert.Equal("00:00:02", beforeFirstSwitchByTwo.CountdownText, "Отсчёт за две секунды до переключения");

            WorkTimeState beforeFirstEnd = At(2026, 12, 28, 3, 59, 59, 1);
            TestAssert.Equal(TariffPeriod.ExpensiveTime, beforeFirstEnd.Period, "Перед 04:00 ещё Дорогое время");
            TestAssert.Equal("00:00:01", beforeFirstEnd.CountdownText, "Отсчёт перед 04:00");

            WorkTimeState beforeSecondEnd = At(2026, 12, 28, 9, 59, 59, 999);
            TestAssert.Equal(TariffPeriod.ExpensiveTime, beforeSecondEnd.Period, "Перед 10:00 ещё Дорогое время");
            TestAssert.Equal("00:00:01", beforeSecondEnd.CountdownText, "Отсчёт перед 10:00");

            WorkTimeState exactDay = At(2026, 12, 27, 1, 0, 0);
            TestAssert.Equal(TimeSpan.FromDays(1).Ticks / TimeSpan.TicksPerSecond, exactDay.CountdownSeconds, "Ровно 24 часа");
            TestAssert.Equal("1 д 00:00:00", exactDay.CountdownText, "Ровно 24 часа форматируются с днями");

            WorkTimeState almostDay = At(2026, 12, 27, 1, 0, 0, 500);
            TestAssert.Equal("1 д 00:00:00", almostDay.CountdownText, "23:59:59,5 после округления дают 24 часа");

            WorkTimeState lessThanDay = At(2026, 12, 27, 1, 0, 1);
            TestAssert.Equal("23:59:59", lessThanDay.CountdownText, "23:59:59 форматируется без дней");

            WorkTimeState overDay = At(2026, 12, 27, 0, 59, 59);
            TestAssert.Equal("1 д 00:00:01", overDay.CountdownText, "24 часа и одна секунда");
        }

        private static void YearBoundaryIsHandled()
        {
            WorkTimeState newYearEveMorning = At(2026, 12, 31, 10, 0, 0);
            TestAssert.Equal(TariffPeriod.CheapTime, newYearEveMorning.Period, "31.12.2026 10:00 UTC");
            TestAssert.Equal(Utc(2027, 1, 1, 1, 0, 0), newYearEveMorning.NextSwitchUtc, "Переключение 01.01.2027");
            TestAssert.Equal("15:00:00", newYearEveMorning.CountdownText, "Отсчёт через Новый год");

            WorkTimeState newYearEveNight = At(2026, 12, 31, 23, 59, 59);
            TestAssert.Equal("01:00:01", newYearEveNight.CountdownText, "Отсчёт за секунду до 2027 года");

            WorkTimeState newYearMorningEnd = At(2027, 1, 1, 3, 59, 59);
            TestAssert.Equal(TariffPeriod.ExpensiveTime, newYearMorningEnd.Period, "01.01.2027 03:59:59");
            TestAssert.Equal(Utc(2027, 1, 1, 4, 0, 0), newYearMorningEnd.NextSwitchUtc, "Конец интервала 01.01.2027");
            TestAssert.Equal("00:00:01", newYearMorningEnd.CountdownText, "Отсчёт 01.01.2027");

            WorkTimeState newYearFridayAfternoon = At(2027, 1, 1, 10, 0, 0);
            TestAssert.Equal(TariffPeriod.CheapTime, newYearFridayAfternoon.Period, "01.01.2027 10:00");
            TestAssert.Equal(Utc(2027, 1, 4, 1, 0, 0), newYearFridayAfternoon.NextSwitchUtc, "Понедельник 04.01.2027");
            TestAssert.Equal("2 д 15:00:00", newYearFridayAfternoon.CountdownText, "Отсчёт через выходные января");
        }

        private static void HolidaysMakeWeekdaysCheap()
        {
            HolidayCalendar holidays = new HolidayCalendar(new DateTime[]
            {
                new DateTime(2026, 12, 29)
            });

            WorkTimeState holidayAtNight = At(2026, 12, 29, 3, 0, 0, holidays: holidays);
            TestAssert.Equal(TariffPeriod.CheapTime, holidayAtNight.Period, "Вторник, являющийся Государственным праздником Китая, 03:00 UTC");
            TestAssert.Equal(CheapLabel, holidayAtNight.PeriodLabel, "Бейдж в Государственный праздник Китая");
            TestAssert.Equal(Utc(2026, 12, 30, 1, 0, 0), holidayAtNight.NextSwitchUtc, "Следующее переключение после Государственного праздника Китая");
            TestAssert.Equal("22:00:00", holidayAtNight.CountdownText, "Отсчёт в Государственный праздник Китая");

            WorkTimeState dayBeforeHoliday = At(2026, 12, 28, 10, 0, 0, holidays: holidays);
            TestAssert.Equal(Utc(2026, 12, 30, 1, 0, 0), dayBeforeHoliday.NextSwitchUtc, "Государственный праздник Китая пропускается");
            TestAssert.Equal("1 д 15:00:00", dayBeforeHoliday.CountdownText, "Отсчёт через Государственный праздник Китая");
        }

        private static void HolidaysAreSkippedAcrossNewYear()
        {
            HolidayCalendar holidays = new HolidayCalendar(new DateTime[]
            {
                new DateTime(2026, 12, 31),
                new DateTime(2027, 1, 1)
            });

            WorkTimeState newYearEve = At(2026, 12, 31, 10, 0, 0, holidays: holidays);
            TestAssert.Equal(TariffPeriod.CheapTime, newYearEve.Period, "Канун Нового года — Государственный праздник Китая");
            TestAssert.Equal(Utc(2027, 1, 4, 1, 0, 0), newYearEve.NextSwitchUtc, "Первый рабочий понедельник 2027 года");
            TestAssert.Equal("3 д 15:00:00", newYearEve.CountdownText, "Отсчёт через Государственные праздники Китая и выходные");
        }

        private static void LocalClockUsesLocalTimeZone()
        {
            WorkTimeState moscow = At(2026, 12, 26, 20, 6, 46, localZone: Moscow);
            TestAssert.Equal("23:06:46", moscow.ClockText, "Часы в Москве");
            TestAssert.Equal("местное", moscow.ZoneLabel, "Подпись зоны");
            TestAssert.Equal(TariffPeriod.CheapTime, moscow.Period, "Период в Москве");
            TestAssert.Equal(Utc(2026, 12, 28, 1, 0, 0), moscow.NextSwitchUtc, "Следующее переключение для Москвы");
            TestAssert.Equal("1 д 04:53:14", moscow.CountdownText, "Отсчёт для Москвы");

            WorkTimeState afterLocalMidnight = At(2026, 12, 26, 21, 30, 0, localZone: Moscow);
            TestAssert.Equal("00:30:00", afterLocalMidnight.ClockText, "Местные часы после полуночи");
            TestAssert.Equal(TariffPeriod.CheapTime, afterLocalMidnight.Period, "Период считается по UTC, а не по местной дате");
            TestAssert.Equal("1 д 03:30:00", afterLocalMidnight.CountdownText, "Отсчёт после местной полуночи");

            WorkTimeState utcZone = At(2026, 12, 28, 1, 0, 0, localZone: TimeZoneInfo.Utc);
            TestAssert.Equal("01:00:00", utcZone.ClockText, "Часы в UTC при системной зоне UTC");
            TestAssert.Equal("местное", utcZone.ZoneLabel, "Подпись зоны для локального времени");
            TestAssert.Equal(TariffPeriod.ExpensiveTime, utcZone.Period, "Период в UTC");
        }

        private static void CountdownIsNeverZeroBeforeSwitch()
        {
            for (int second = 0; second < 60; second++)
            {
                WorkTimeState secondWithinMinute = At(2026, 12, 28, 0, 59, second, 999);
                TestAssert.True(secondWithinMinute.CountdownSeconds > 0, "Отсчёт должен быть больше нуля");
                TestAssert.True(secondWithinMinute.CountdownText != "00:00:00", "Отсчёт не должен показывать 00:00:00 до переключения");
                TestAssert.True(secondWithinMinute.NextSwitchUtc > Utc(2026, 12, 28, 0, 59, second).AddMilliseconds(999), "Следующее переключение должно быть в будущем");
            }

            WorkTimeState justBeforeSwitch = At(2026, 12, 28, 0, 59, 59, 999);
            TestAssert.Equal("00:00:01", justBeforeSwitch.CountdownText, "Последняя миллисекунда перед переключением");
            TestAssert.Equal(TariffPeriod.CheapTime, justBeforeSwitch.Period, "До переключения период не меняется");

            WorkTimeState atSwitch = At(2026, 12, 28, 1, 0, 0);
            TestAssert.Equal(TariffPeriod.ExpensiveTime, atSwitch.Period, "В момент Следующего переключения уже идёт Дорогое время");
        }

        private static void UtcModeShowsUtcClockAndLabel()
        {
            WorkTimeState utc = At(2026, 12, 26, 20, 6, 46, localZone: Moscow, displayMode: ClockDisplayMode.Utc);
            TestAssert.Equal("20:06:46", utc.ClockText, "Часы в UTC");
            TestAssert.Equal("UTC", utc.ZoneLabel, "Подпись зоны в режиме UTC");

            WorkTimeState local = At(2026, 12, 26, 20, 6, 46, localZone: Moscow, displayMode: ClockDisplayMode.Local);
            TestAssert.Equal("23:06:46", local.ClockText, "Часы в местном времени");
            TestAssert.Equal("местное", local.ZoneLabel, "Подпись зоны в местном режиме");

            WorkTimeState utcAtBoundary = At(2026, 12, 28, 1, 0, 0, localZone: Moscow, displayMode: ClockDisplayMode.Utc);
            TestAssert.Equal("01:00:00", utcAtBoundary.ClockText, "Часы UTC на границе Дорогого времени");
            TestAssert.Equal("UTC", utcAtBoundary.ZoneLabel, "Подпись зоны UTC на границе");
            TestAssert.Equal(TariffPeriod.ExpensiveTime, utcAtBoundary.Period, "Период на границе");
        }

        private static void UtcModeDoesNotChangePeriodOrCountdown()
        {
            DateTimeOffset[] moments = new DateTimeOffset[]
            {
                Utc(2026, 12, 26, 20, 6, 46),
                Utc(2026, 12, 28, 0, 59, 59),
                Utc(2026, 12, 28, 1, 0, 0),
                Utc(2026, 12, 28, 9, 59, 59),
                Utc(2026, 12, 28, 10, 0, 0),
                Utc(2027, 1, 1, 3, 30, 0)
            };

            foreach (DateTimeOffset moment in moments)
            {
                WorkTimeState local = WorkTimeEngine.Calculate(
                    moment,
                    HolidayCalendar.Empty,
                    Moscow,
                    ClockDisplayMode.Local);
                WorkTimeState utc = WorkTimeEngine.Calculate(
                    moment,
                    HolidayCalendar.Empty,
                    Moscow,
                    ClockDisplayMode.Utc);

                string context = "Момент " + moment.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) + " UTC";
                TestAssert.Equal(local.Period, utc.Period, context + ": период");
                TestAssert.Equal(local.PeriodLabel, utc.PeriodLabel, context + ": бейдж");
                TestAssert.Equal(local.NextSwitchUtc, utc.NextSwitchUtc, context + ": Следующее переключение");
                TestAssert.Equal(local.CountdownSeconds, utc.CountdownSeconds, context + ": секунды отсчёта");
                TestAssert.Equal(local.CountdownLabel, utc.CountdownLabel, context + ": подпись отсчёта");
                TestAssert.Equal(local.CountdownText, utc.CountdownText, context + ": значение отсчёта");
                TestAssert.Equal("местное", local.ZoneLabel, context + ": подпись местной зоны");
                TestAssert.Equal("UTC", utc.ZoneLabel, context + ": подпись UTC");
                TestAssert.True(local.ClockText != utc.ClockText, context + ": часы режимов различаются");
            }
        }

        private static void SpringFestival2026UsesFixtureHolidays()
        {
            HolidayCalendar holidays = FixtureHolidays();

            WorkTimeState holidayMorning = At(2026, 2, 17, 3, 0, 0, holidays: holidays);
            TestAssert.Equal(TariffPeriod.CheapTime, holidayMorning.Period, "Вторник, приходящийся на Государственный праздник Китая, 17.02.2026 03:00 UTC");
            TestAssert.Equal(CheapLabel, holidayMorning.PeriodLabel, "Бейдж в Государственный праздник Китая (вторник 17.02.2026)");
            TestAssert.Equal(Utc(2026, 2, 24, 1, 0, 0), holidayMorning.NextSwitchUtc, "Первое переключение после Государственных праздников Китая 2026");
            TestAssert.Equal("6 д 22:00:00", holidayMorning.CountdownText, "Отсчёт через Государственные праздники Китая 2026");

            WorkTimeState dayBeforeHolidayEnd = At(2026, 2, 24, 0, 59, 59, holidays: holidays);
            TestAssert.Equal(TariffPeriod.CheapTime, dayBeforeHolidayEnd.Period, "За секунду до 01:00 24.02.2026");
            TestAssert.Equal(Utc(2026, 2, 24, 1, 0, 0), dayBeforeHolidayEnd.NextSwitchUtc, "Следующее переключение 24.02.2026");
            TestAssert.Equal("00:00:01", dayBeforeHolidayEnd.CountdownText, "Отсчёт 24.02.2026");

            WorkTimeState afterHoliday = At(2026, 2, 24, 1, 0, 0, holidays: holidays);
            TestAssert.Equal(TariffPeriod.ExpensiveTime, afterHoliday.Period, "День после Государственных праздников Китая 24.02.2026 01:00 UTC");
            TestAssert.Equal(ExpensiveLabel, afterHoliday.PeriodLabel, "Бейдж в день после Государственных праздников Китая 2026");
            TestAssert.Equal(Utc(2026, 2, 24, 4, 0, 0), afterHoliday.NextSwitchUtc, "Конец интервала 24.02.2026");
            TestAssert.Equal("03:00:00", afterHoliday.CountdownText, "Отсчёт 24.02.2026 после 01:00");

            WorkTimeState makeUpSaturday = At(2026, 2, 14, 3, 0, 0, holidays: holidays);
            TestAssert.Equal(TariffPeriod.CheapTime, makeUpSaturday.Period, "Перенесённая рабочая суббота 14.02.2026 остаётся Дешёвым временем");
            TestAssert.Equal(Utc(2026, 2, 24, 1, 0, 0), makeUpSaturday.NextSwitchUtc, "Перенесённая суббота не создаёт Дорогое время");
            TestAssert.Equal("9 д 22:00:00", makeUpSaturday.CountdownText, "Отсчёт от перенесённой субботы 2026");

            WorkTimeState makeUpSunday = At(2026, 1, 4, 3, 0, 0, holidays: holidays);
            TestAssert.Equal(TariffPeriod.CheapTime, makeUpSunday.Period, "Перенесённое рабочее воскресенье 04.01.2026 остаётся Дешёвым временем");
            TestAssert.Equal(Utc(2026, 1, 5, 1, 0, 0), makeUpSunday.NextSwitchUtc, "Следующее переключение 05.01.2026");
            TestAssert.Equal("22:00:00", makeUpSunday.CountdownText, "Отсчёт от перенесённого воскресенья 2026");
        }

        private static void SpringFestival2027UsesFixtureHolidays()
        {
            HolidayCalendar holidays = FixtureHolidays();

            WorkTimeState holidayMorning = At(2027, 2, 8, 3, 0, 0, holidays: holidays);
            TestAssert.Equal(TariffPeriod.CheapTime, holidayMorning.Period, "Понедельник, приходящийся на Государственный праздник Китая, 08.02.2027 03:00 UTC");
            TestAssert.Equal(CheapLabel, holidayMorning.PeriodLabel, "Бейдж в Государственный праздник Китая (понедельник 08.02.2027)");
            TestAssert.Equal(Utc(2027, 2, 15, 1, 0, 0), holidayMorning.NextSwitchUtc, "Первое переключение после Государственных праздников Китая 2027");
            TestAssert.Equal("6 д 22:00:00", holidayMorning.CountdownText, "Отсчёт через Государственные праздники Китая 2027");

            WorkTimeState makeUpSunday = At(2027, 2, 14, 3, 0, 0, holidays: holidays);
            TestAssert.Equal(TariffPeriod.CheapTime, makeUpSunday.Period, "Перенесённое рабочее воскресенье 14.02.2027 остаётся Дешёвым временем");
            TestAssert.Equal(Utc(2027, 2, 15, 1, 0, 0), makeUpSunday.NextSwitchUtc, "Следующее переключение 15.02.2027");
            TestAssert.Equal("22:00:00", makeUpSunday.CountdownText, "Отсчёт от перенесённого воскресенья 2027");

            WorkTimeState afterHoliday = At(2027, 2, 15, 1, 0, 0, holidays: holidays);
            TestAssert.Equal(TariffPeriod.ExpensiveTime, afterHoliday.Period, "День после Государственных праздников Китая 15.02.2027 01:00 UTC");
            TestAssert.Equal(ExpensiveLabel, afterHoliday.PeriodLabel, "Бейдж в день после Государственных праздников Китая 2027");
            TestAssert.Equal(Utc(2027, 2, 15, 4, 0, 0), afterHoliday.NextSwitchUtc, "Конец интервала 15.02.2027");
            TestAssert.Equal("03:00:00", afterHoliday.CountdownText, "Отсчёт 15.02.2027 после 01:00");
        }

        private static void FixtureHolidaysSkipNewYear()
        {
            HolidayCalendar holidays = FixtureHolidays();

            WorkTimeState newYearEve = At(2026, 12, 31, 10, 0, 0, holidays: holidays);
            TestAssert.Equal(TariffPeriod.CheapTime, newYearEve.Period, "31.12.2026 10:00 UTC");
            TestAssert.Equal(Utc(2027, 1, 4, 1, 0, 0), newYearEve.NextSwitchUtc, "Первый рабочий понедельник 2027 года");
            TestAssert.Equal("3 д 15:00:00", newYearEve.CountdownText, "Отсчёт через Государственные праздники Китая и выходные Нового года");

            WorkTimeState newYearDay = At(2027, 1, 1, 3, 0, 0, holidays: holidays);
            TestAssert.Equal(TariffPeriod.CheapTime, newYearDay.Period, "01.01.2027 — Государственный праздник Китая");
            TestAssert.Equal(Utc(2027, 1, 4, 1, 0, 0), newYearDay.NextSwitchUtc, "Следующее переключение после 01.01.2027");
            TestAssert.Equal("2 д 22:00:00", newYearDay.CountdownText, "Отсчёт от 01.01.2027");

            WorkTimeState afterNewYear = At(2027, 1, 4, 1, 0, 0, holidays: holidays);
            TestAssert.Equal(TariffPeriod.ExpensiveTime, afterNewYear.Period, "04.01.2027 01:00 UTC");
            TestAssert.Equal(Utc(2027, 1, 4, 4, 0, 0), afterNewYear.NextSwitchUtc, "Конец интервала 04.01.2027");
            TestAssert.Equal("03:00:00", afterNewYear.CountdownText, "Отсчёт 04.01.2027");
        }

        private static HolidayCalendar FixtureHolidays()
        {
            return HolidayCalendar.Combine(new HolidayCalendar[]
            {
                HolidayJsonParser.Parse(TestFiles.ReadFixture("2026.json"), 2026),
                HolidayJsonParser.Parse(TestFiles.ReadFixture("2027.json"), 2027)
            });
        }

        private static WorkTimeState At(
            int year,
            int month,
            int day,
            int hour,
            int minute,
            int second,
            int millisecond = 0,
            HolidayCalendar holidays = null,
            TimeZoneInfo localZone = null,
            ClockDisplayMode? displayMode = null)
        {
            DateTimeOffset utcNow = Utc(year, month, day, hour, minute, second).AddMilliseconds(millisecond);
            if (displayMode.HasValue)
            {
                return WorkTimeEngine.Calculate(
                    utcNow,
                    holidays ?? HolidayCalendar.Empty,
                    localZone ?? TimeZoneInfo.Utc,
                    displayMode.Value);
            }

            return WorkTimeEngine.Calculate(
                utcNow,
                holidays ?? HolidayCalendar.Empty,
                localZone ?? TimeZoneInfo.Utc);
        }

        private static DateTimeOffset Utc(
            int year,
            int month,
            int day,
            int hour,
            int minute,
            int second)
        {
            return new DateTimeOffset(year, month, day, hour, minute, second, TimeSpan.Zero);
        }

        private sealed class BoundaryCase
        {
            public string Name { get; private set; }
            public int Hour { get; private set; }
            public int Minute { get; private set; }
            public int Second { get; private set; }
            public TariffPeriod Period { get; private set; }
            public DateTimeOffset NextSwitch { get; private set; }
            public string CountdownText { get; private set; }

            public BoundaryCase(
                string name,
                int hour,
                int minute,
                int second,
                TariffPeriod period,
                DateTimeOffset nextSwitch,
                string countdownText)
            {
                Name = name;
                Hour = hour;
                Minute = minute;
                Second = second;
                Period = period;
                NextSwitch = nextSwitch;
                CountdownText = countdownText;
            }
        }
    }
}
