using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using DeepSeekWorkTime.Settings;
using DeepSeekWorkTime.UI;
using DeepSeekWorkTime.WorkTime;

namespace DeepSeekWorkTime.Tests
{
    internal static class ThemeTests
    {
        public static void Register(List<TestCase> tests)
        {
            tests.Add(new TestCase(
                "Тёмная тема используется по умолчанию",
                DarkThemeIsDefault));
            tests.Add(new TestCase(
                "Выбранная тема сохраняется в settings.json и читается после перезапуска",
                ThemeRoundTrip));
            tests.Add(new TestCase(
                "Старые настройки без темы читаются с тёмной темой и сохраняют utc и позицию",
                OldSettingsWithoutThemeStayCompatible));
            tests.Add(new TestCase(
                "Неизвестное значение темы даёт тёмную тему, не теряя остальные настройки",
                UnknownThemeFallsBackToDark));
            tests.Add(new TestCase(
                "Кнопка темы переключает режимы по кругу тёмная → светлая → прозрачная → тёмная",
                ThemeCyclesInOrder));
            tests.Add(new TestCase(
                "Значок и русская подсказка указывают следующую тему",
                ThemeButtonShowsNextTheme));
            tests.Add(new TestCase(
                "Палитры тёмной, светлой и прозрачной тем соответствуют спецификации",
                ThemePalettesMatchSpecification));
            tests.Add(new TestCase(
                "Прозрачная тема имеет 75% непрозрачности фона и цвета тёмной палитры",
                TransparentPaletteIsSeventyFivePercentBackground));
            tests.Add(new TestCase(
                "Кнопка темы находится в правом верхнем углу рядом с крестиком и не пересекает его",
                ThemeButtonIsInTopRightNextToCloseButton));
            tests.Add(new TestCase(
                "Переключение темы не меняет период, подпись зоны, отсчёт и Следующее переключение",
                ThemeSwitchingDoesNotChangeTimeState));
        }

        private static void DarkThemeIsDefault()
        {
            using (TempDirectory temp = TestFiles.CreateTempDirectory())
            {
                SettingsStore store = new SettingsStore(TestFiles.SettingsFile(temp.Path));
                WidgetSettings settings = store.Load();

                TestAssert.Equal(WidgetTheme.Dark, settings.Theme, "Тема по умолчанию для отсутствующего файла");
                TestAssert.Equal(WidgetTheme.Dark, new WidgetSettings().Theme, "Тема по умолчанию для новых настроек");
            }
        }

        private static void ThemeRoundTrip()
        {
            WidgetTheme[] themes = TestFiles.CreateThemes();
            string[] storageValues = new string[] { "dark", "light", "transparent" };

            for (int index = 0; index < themes.Length; index++)
            {
                WidgetTheme theme = themes[index];
                using (TempDirectory temp = TestFiles.CreateTempDirectory())
                {
                    string path = TestFiles.SettingsFile(temp.Path);
                    SettingsStore store = new SettingsStore(path);
                    WidgetSettings settings = new WidgetSettings();
                    settings.Theme = theme;
                    settings.UseUtc = true;
                    settings.SetSavedPosition(new Point(11, 22));

                    TestAssert.True(store.TrySave(settings), "Сохранение темы " + theme);

                    string json = File.ReadAllText(path, Encoding.UTF8);
                    TestAssert.True(
                        json.Contains("\"theme\":\"" + storageValues[index] + "\""),
                        "settings.json содержит тему " + storageValues[index] + ": " + json);

                    WidgetSettings loaded = new SettingsStore(path).Load();
                    TestAssert.Equal(theme, loaded.Theme, "Тема после повторного запуска: " + theme);
                    TestAssert.Equal(true, loaded.UseUtc, "UTC сохраняется вместе с темой " + theme);
                    TestAssert.Equal(new Point(11, 22), loaded.GetSavedPosition().Value, "Позиция сохраняется вместе с темой " + theme);
                }
            }
        }

        private static void OldSettingsWithoutThemeStayCompatible()
        {
            using (TempDirectory temp = TestFiles.CreateTempDirectory())
            {
                string path = TestFiles.SettingsFile(temp.Path);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(
                    path,
                    "{\"utc\":true,\"left\":-12,\"top\":34}",
                    Encoding.UTF8);

                WidgetSettings loaded = new SettingsStore(path).Load();

                TestAssert.Equal(WidgetTheme.Dark, loaded.Theme, "Старый файл без темы даёт тёмную тему");
                TestAssert.Equal(true, loaded.UseUtc, "Старый файл сохраняет utc");
                TestAssert.Equal(new Point(-12, 34), loaded.GetSavedPosition().Value, "Старый файл сохраняет позицию");
            }
        }

        private static void UnknownThemeFallsBackToDark()
        {
            string[] payloads = new string[]
            {
                "{\"utc\":true,\"left\":12,\"top\":34,\"theme\":\"neon\"}",
                "{\"utc\":true,\"left\":12,\"top\":34,\"theme\":\"\"}",
                "{\"utc\":true,\"left\":12,\"top\":34,\"theme\":null}"
            };

            foreach (string payload in payloads)
            {
                using (TempDirectory temp = TestFiles.CreateTempDirectory())
                {
                    string path = TestFiles.SettingsFile(temp.Path);
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    File.WriteAllText(path, payload, Encoding.UTF8);

                    WidgetSettings loaded = new SettingsStore(path).Load();

                    TestAssert.Equal(WidgetTheme.Dark, loaded.Theme, "Неизвестная тема даёт тёмную: " + payload);
                    TestAssert.Equal(true, loaded.UseUtc, "utc сохраняется при неизвестной теме: " + payload);
                    TestAssert.Equal(new Point(12, 34), loaded.GetSavedPosition().Value, "Позиция сохраняется при неизвестной теме: " + payload);
                }
            }
        }

        private static void ThemeCyclesInOrder()
        {
            TestAssert.Equal(WidgetTheme.Light, WidgetThemeRules.Next(WidgetTheme.Dark), "Тёмная → светлая");
            TestAssert.Equal(WidgetTheme.Transparent, WidgetThemeRules.Next(WidgetTheme.Light), "Светлая → прозрачная");
            TestAssert.Equal(WidgetTheme.Dark, WidgetThemeRules.Next(WidgetTheme.Transparent), "Прозрачная → тёмная");
        }

        private static void ThemeButtonShowsNextTheme()
        {
            TestAssert.Equal("☀", WidgetThemeRules.NextIcon(WidgetTheme.Dark), "Значок следующей светлой темы");
            TestAssert.Equal("◐", WidgetThemeRules.NextIcon(WidgetTheme.Light), "Значок следующей прозрачной темы");
            TestAssert.Equal("☾", WidgetThemeRules.NextIcon(WidgetTheme.Transparent), "Значок следующей тёмной темы");

            TestAssert.Equal(
                "Следующая тема: светлая",
                WidgetThemeRules.NextTooltip(WidgetTheme.Dark),
                "Подсказка следующей светлой темы");
            TestAssert.Equal(
                "Следующая тема: прозрачная",
                WidgetThemeRules.NextTooltip(WidgetTheme.Light),
                "Подсказка следующей прозрачной темы");
            TestAssert.Equal(
                "Следующая тема: тёмная",
                WidgetThemeRules.NextTooltip(WidgetTheme.Transparent),
                "Подсказка следующей тёмной темы");
        }

        private static void ThemePalettesMatchSpecification()
        {
            WidgetThemePalette dark = WidgetThemePalette.For(WidgetTheme.Dark);
            TestAssert.Equal(Color.FromArgb(255, 0x12, 0x17, 0x1D), dark.Background, "Фон тёмной темы");
            TestAssert.Equal(Color.FromArgb(255, 0xEA, 0xF0, 0xF7), dark.PrimaryText, "Основной текст тёмной темы");
            TestAssert.Equal(Color.FromArgb(255, 0x8B, 0x99, 0xAA), dark.MutedText, "Приглушённый текст тёмной темы");
            TestAssert.Equal(Color.FromArgb(255, 0x3D, 0xE0, 0x8A), dark.CheapTimeColor, "Цвет Дешёвого времени тёмной темы");
            TestAssert.Equal(Color.FromArgb(255, 0xFF, 0x6B, 0x6E), dark.ExpensiveTimeColor, "Цвет Дорогого времени тёмной темы");

            WidgetThemePalette light = WidgetThemePalette.For(WidgetTheme.Light);
            TestAssert.Equal(Color.FromArgb(255, 0xF4, 0xF6, 0xF9), light.Background, "Фон светлой темы");
            TestAssert.Equal(Color.FromArgb(255, 0x17, 0x21, 0x2B), light.PrimaryText, "Основной текст светлой темы");
            TestAssert.Equal(Color.FromArgb(255, 0x5B, 0x68, 0x78), light.MutedText, "Приглушённый текст светлой темы");
            TestAssert.Equal(Color.FromArgb(255, 0x0B, 0x7A, 0x55), light.CheapTimeColor, "Цвет Дешёвого времени светлой темы");
            TestAssert.Equal(Color.FromArgb(255, 0xC9, 0x2A, 0x2A), light.ExpensiveTimeColor, "Цвет Дорогого времени светлой темы");
        }

        private static void TransparentPaletteIsSeventyFivePercentBackground()
        {
            WidgetThemePalette dark = WidgetThemePalette.For(WidgetTheme.Dark);
            WidgetThemePalette transparent = WidgetThemePalette.For(WidgetTheme.Transparent);

            TestAssert.Equal(191, transparent.Background.A, "Непрозрачность фона прозрачной темы — 75%");
            TestAssert.Equal(0x12, transparent.Background.R, "Красный канал фона прозрачной темы");
            TestAssert.Equal(0x17, transparent.Background.G, "Зелёный канал фона прозрачной темы");
            TestAssert.Equal(0x1D, transparent.Background.B, "Синий канал фона прозрачной темы");
            TestAssert.Equal(dark.PrimaryText, transparent.PrimaryText, "Основной текст прозрачной темы из тёмной палитры");
            TestAssert.Equal(dark.MutedText, transparent.MutedText, "Приглушённый текст прозрачной темы из тёмной палитры");
            TestAssert.Equal(dark.CheapTimeColor, transparent.CheapTimeColor, "Цвет Дешёвого времени прозрачной темы из тёмной палитры");
            TestAssert.Equal(dark.ExpensiveTimeColor, transparent.ExpensiveTimeColor, "Цвет Дорогого времени прозрачной темы из тёмной палитры");
        }

        private static void ThemeButtonIsInTopRightNextToCloseButton()
        {
            RectangleF theme = WidgetLayout.ThemeButtonBounds(1f);
            RectangleF close = WidgetLayout.CloseButtonBounds(1f);

            TestAssert.True(theme.Left > WidgetLayout.LogicalWidth / 2f, "Кнопка темы в правой половине окна");
            TestAssert.True(theme.Top >= 0f && theme.Bottom <= WidgetLayout.LogicalHeight / 4f, "Кнопка темы в верхней полосе");
            TestAssert.True(theme.Right <= close.Left, "Кнопка темы не пересекает крестик");
            TestAssert.True(close.Left - theme.Right <= 16f, "Кнопка темы рядом с крестиком");

            TestAssert.Equal(
                WidgetControl.Theme,
                WidgetLayout.HitTest(1f, (int)theme.Left + 5, (int)theme.Top + 5),
                "Точка внутри кнопки темы попадает в неё");
            TestAssert.True(
                WidgetLayout.HitTest(1f, (int)close.Left + 5, (int)close.Top + 5) != WidgetControl.Theme,
                "Точка внутри крестика не считается кнопкой темы");

            RectangleF scaled = WidgetLayout.ThemeButtonBounds(1.5f);
            TestAssert.Equal(
                WidgetControl.Theme,
                WidgetLayout.HitTest(1.5f, (int)scaled.Left + 5, (int)scaled.Top + 5),
                "Хит-область кнопки темы масштабируется вместе с окном");
        }

        private static void ThemeSwitchingDoesNotChangeTimeState()
        {
            WidgetSettings settings = new WidgetSettings();
            HolidayCalendar holidays = new HolidayCalendar(new DateTime[]
            {
                new DateTime(2026, 12, 29)
            });
            DateTimeOffset moment = new DateTimeOffset(2026, 12, 28, 10, 0, 0, TimeSpan.Zero);
            TimeZoneInfo localZone = TimeZoneInfo.CreateCustomTimeZone(
                "ThemeTestZone",
                TimeSpan.FromHours(3),
                "Тестовая зона",
                "Тестовая зона");

            foreach (ClockDisplayMode mode in new ClockDisplayMode[] { ClockDisplayMode.Local, ClockDisplayMode.Utc })
            {
                settings.Theme = WidgetTheme.Dark;
                WorkTimeState before = WorkTimeEngine.Calculate(moment, holidays, localZone, mode);

                for (int step = 0; step < 3; step++)
                {
                    settings.Theme = WidgetThemeRules.Next(settings.Theme);
                    WorkTimeState after = WorkTimeEngine.Calculate(moment, holidays, localZone, mode);

                    TestAssert.Equal(before.Period, after.Period, "Тема не меняет период: " + settings.Theme);
                    TestAssert.Equal(before.ZoneLabel, after.ZoneLabel, "Тема не меняет подпись зоны: " + settings.Theme);
                    TestAssert.Equal(before.CountdownText, after.CountdownText, "Тема не меняет отсчёт: " + settings.Theme);
                    TestAssert.Equal(before.NextSwitchUtc, after.NextSwitchUtc, "Тема не меняет Следующее переключение: " + settings.Theme);
                }
            }
        }
    }
}
