using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using DeepSeekWorkTime.Infrastructure;
using DeepSeekWorkTime.Settings;

namespace DeepSeekWorkTime.Tests
{
    internal static class SettingsTests
    {
        public static void Register(List<TestCase> tests)
        {
            tests.Add(new TestCase(
                "Пути данных приложения строятся от LocalAppData",
                PathsAreBasedOnLocalAppData));
            tests.Add(new TestCase(
                "Пути по умолчанию указывают в LocalAppData пользователя",
                DefaultPathsUseUserLocalAppData));
            tests.Add(new TestCase(
                "Отсутствующий файл настроек даёт значения по умолчанию",
                MissingSettingsFileGivesDefaults));
            tests.Add(new TestCase(
                "Настройки сохраняются в settings.json и читаются обратно",
                SettingsRoundTrip));
            tests.Add(new TestCase(
                "Повреждённый settings.json даёт значения по умолчанию",
                CorruptSettingsFileGivesDefaults));
            tests.Add(new TestCase(
                "Неизвестные поля и неполная позиция не ломают настройки",
                UnknownFieldsAndPartialPositionAreTolerated));
            tests.Add(new TestCase(
                "Повторное сохранение перезаписывает settings.json",
                SavingAgainOverwritesExistingFile));
            tests.Add(new TestCase(
                "Ошибка записи настроек не выбрасывает исключение",
                SaveFailureIsReportedWithoutException));
        }

        private static void PathsAreBasedOnLocalAppData()
        {
            string root = Path.Combine("C:", "Users", "Test", "AppData", "Local");
            AppPaths paths = new AppPaths(root);

            TestAssert.Equal(
                Path.Combine(root, "DeepSeek WorkTime"),
                paths.DataDirectory,
                "Папка данных приложения");
            TestAssert.Equal(
                Path.Combine(root, "DeepSeek WorkTime", "settings.json"),
                paths.SettingsFilePath,
                "Файл настроек");
            TestAssert.Equal(
                Path.Combine(root, "DeepSeek WorkTime", "holidays-2026.json"),
                paths.HolidayCacheFilePath(2026),
                "Файл кэша Государственных праздников Китая на год");
            TestAssert.Equal(
                Path.Combine(root, "DeepSeek WorkTime", "app.log"),
                paths.LogFilePath,
                "Файл лога приложения");
        }

        private static void DefaultPathsUseUserLocalAppData()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            AppPaths paths = new AppPaths();

            TestAssert.Equal(
                Path.Combine(localAppData, "DeepSeek WorkTime", "settings.json"),
                paths.SettingsFilePath,
                "Файл настроек по умолчанию");
            TestAssert.Equal(
                Path.Combine(localAppData, "DeepSeek WorkTime", "holidays-2027.json"),
                paths.HolidayCacheFilePath(2027),
                "Кэш Государственных праздников Китая по умолчанию");
        }

        private static void MissingSettingsFileGivesDefaults()
        {
            WithTempSettingsStore(delegate(string directory, SettingsStore store)
            {
                WidgetSettings settings = store.Load();

                TestAssert.Equal(false, settings.UseUtc, "Режим UTC по умолчанию выключен");
                TestAssert.Equal(false, settings.GetSavedPosition().HasValue, "Сохранённой позиции нет");
                TestAssert.True(!File.Exists(SettingsFile(directory)), "Чтение не создаёт файл настроек");
            });
        }

        private static void SettingsRoundTrip()
        {
            WithTempSettingsStore(delegate(string directory, SettingsStore store)
            {
                WidgetSettings settings = new WidgetSettings();
                settings.UseUtc = true;
                settings.SetSavedPosition(new Point(321, -45));

                TestAssert.True(store.TrySave(settings), "Сохранение настроек");

                string path = SettingsFile(directory);
                TestAssert.True(File.Exists(path), "Файл settings.json создан");
                byte[] bytes = File.ReadAllBytes(path);
                TestAssert.True(
                    !(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF),
                    "settings.json записан в UTF-8 без BOM");
                TestAssert.True(
                    File.ReadAllText(path, System.Text.Encoding.UTF8).Contains("\"utc\""),
                    "JSON содержит поле utc");

                WidgetSettings loaded = store.Load();
                TestAssert.Equal(true, loaded.UseUtc, "Режим UTC после чтения");
                TestAssert.Equal(true, loaded.GetSavedPosition().HasValue, "Сохранённая позиция после чтения");
                TestAssert.Equal(new Point(321, -45), loaded.GetSavedPosition().Value, "Позиция окна после чтения");
            });
        }

        private static void CorruptSettingsFileGivesDefaults()
        {
            string[] corruptPayloads = new string[]
            {
                "",
                "{",
                "{\"utc\":",
                "{\"utc\":\"yes\"}",
                "{\"left\":\"not a number\"}",
                "not json at all"
            };

            foreach (string payload in corruptPayloads)
            {
                WithTempSettingsStore(delegate(string directory, SettingsStore store)
                {
                    string path = SettingsFile(directory);
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    File.WriteAllText(path, payload, System.Text.Encoding.UTF8);

                    WidgetSettings settings = store.Load();

                    TestAssert.Equal(false, settings.UseUtc, "Режим UTC по умолчанию для " + Quote(payload));
                    TestAssert.Equal(false, settings.GetSavedPosition().HasValue, "Позиции нет для " + Quote(payload));
                });
            }
        }

        private static void UnknownFieldsAndPartialPositionAreTolerated()
        {
            WithTempSettingsStore(delegate(string directory, SettingsStore store)
            {
                string path = SettingsFile(directory);
                Directory.CreateDirectory(Path.GetDirectoryName(path));

                File.WriteAllText(
                    path,
                    "{\"utc\":true,\"left\":100,\"theme\":\"dark\",\"future\":{\"x\":1}}",
                    System.Text.Encoding.UTF8);

                WidgetSettings partial = store.Load();
                TestAssert.Equal(true, partial.UseUtc, "Режим UTC читается");
                TestAssert.Equal(false, partial.GetSavedPosition().HasValue, "Без top позиция не считается сохранённой");

                File.WriteAllText(
                    path,
                    "{\"utc\":false,\"left\":-12,\"top\":34,\"theme\":\"light\"}",
                    System.Text.Encoding.UTF8);

                WidgetSettings full = store.Load();
                TestAssert.Equal(false, full.UseUtc, "Режим UTC false читается");
                TestAssert.Equal(new Point(-12, 34), full.GetSavedPosition().Value, "Позиция читается при лишних полях");
            });
        }

        private static void SavingAgainOverwritesExistingFile()
        {
            WithTempSettingsStore(delegate(string directory, SettingsStore store)
            {
                WidgetSettings first = new WidgetSettings();
                first.SetSavedPosition(new Point(10, 20));
                TestAssert.True(store.TrySave(first), "Первое сохранение");

                WidgetSettings second = new WidgetSettings();
                second.UseUtc = true;
                second.SetSavedPosition(new Point(30, 40));
                TestAssert.True(store.TrySave(second), "Повторное сохранение поверх существующего файла");

                WidgetSettings loaded = store.Load();
                TestAssert.Equal(true, loaded.UseUtc, "Новый режим UTC");
                TestAssert.Equal(new Point(30, 40), loaded.GetSavedPosition().Value, "Новая позиция");
                TestAssert.True(
                    !File.Exists(SettingsFile(directory) + ".tmp"),
                    "Временный файл не остаётся после сохранения");
            });
        }

        private static void SaveFailureIsReportedWithoutException()
        {
            WithTempSettingsStore(delegate(string root, SettingsStore store)
            {
                File.WriteAllText(Path.Combine(root, "DeepSeek WorkTime"), "not a directory", System.Text.Encoding.UTF8);

                bool saved = store.TrySave(new WidgetSettings());

                TestAssert.Equal(false, saved, "Неудачное сохранение возвращает false");
            });
        }

        private static string Quote(string value)
        {
            return "\"" + value + "\"";
        }

        private static void WithTempSettingsStore(Action<string, SettingsStore> test)
        {
            string root = Path.Combine(
                Path.GetTempPath(),
                "DeepSeekWorkTimeTests-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(root);
                SettingsStore store = new SettingsStore(SettingsFile(root));
                test(root, store);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        private static string SettingsFile(string root)
        {
            return Path.Combine(root, "DeepSeek WorkTime", "settings.json");
        }
    }
}
