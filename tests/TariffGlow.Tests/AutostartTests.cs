using System;
using System.Collections.Generic;
using System.Drawing;
using TariffGlow.Infrastructure;
using TariffGlow.UI;

namespace TariffGlow.Tests
{
    internal static class AutostartTests
    {
        public static void Register(List<TestCase> tests)
        {
            tests.Add(new TestCase(
                "Автозапуск по умолчанию выключен, если записи в реестре нет",
                MissingRegistryValueMeansDisabled));
            tests.Add(new TestCase(
                "Включение автозапуска записывает путь к текущему .exe в кавычках в HKCU Run",
                EnablingWritesQuotedExecutablePath));
            tests.Add(new TestCase(
                "Выключение автозапуска удаляет запись реестра, отсутствие записи не ошибка",
                DisablingDeletesRegistryValue));
            tests.Add(new TestCase(
                "При запуске включённый автозапуск обновляет путь в реестре на текущий .exe",
                StartupUpdatesPathOfMovedExecutable));
            tests.Add(new TestCase(
                "Ошибка записи при включении автозапуска возвращает выключенный чекбокс и пишет лог",
                EnableWriteFailureRevertsAndLogs));
            tests.Add(new TestCase(
                "Ошибка удаления при выключении автозапуска оставляет чекбокс включённым и пишет лог",
                DisableDeleteFailureKeepsEnabledAndLogs));
            tests.Add(new TestCase(
                "Ошибка чтения реестра при запуске даёт выключенный чекбокс и пишет лог",
                ReadFailureShowsDisabledAndLogs));
            tests.Add(new TestCase(
                "Ошибка обновления пути при запуске не выключает автозапуск и пишет лог",
                StartupPathUpdateFailureKeepsEnabledAndLogs));
            tests.Add(new TestCase(
                "Квадратик и подпись «Автозапуск» образуют одну хит-область в строке с UTC",
                AutostartCheckboxHitAreaCoversBoxAndLabel));
            tests.Add(new TestCase(
                "Элементы управления, включая «Автозапуск», не начинают перетаскивание окна",
                ControlsDoNotStartWindowDrag));
            tests.Add(new TestCase(
                "Подписи чекбоксов читаемы во всех трёх темах",
                CheckboxLabelsAreReadableInAllThemes));
        }

        private static void MissingRegistryValueMeansDisabled()
        {
            FakeRunRegistry registry = new FakeRunRegistry();
            List<string> log = new List<string>();
            AutostartService service = CreateService(registry, log);

            bool enabled = service.SynchronizeOnStartup();

            TestAssert.Equal(false, enabled, "Чекбокс «Автозапуск» выключен без записи в реестре");
            TestAssert.True(!registry.HasValue(AutostartService.ValueName), "Запись автозапуска не создаётся");
            TestAssert.Equal(0, log.Count, "Ошибок в логе нет");
        }

        private static void EnablingWritesQuotedExecutablePath()
        {
            const string executablePath = @"C:\Apps\TariffGlow\TariffGlow.exe";
            FakeRunRegistry registry = new FakeRunRegistry();
            List<string> log = new List<string>();
            AutostartService service = CreateService(registry, log, executablePath);

            AutostartOperationResult result = service.SetEnabled(true);
            bool enabled = result.IsEnabled;

            TestAssert.Equal(
                @"Software\Microsoft\Windows\CurrentVersion\Run",
                AutostartService.RunKeyPath,
                "Ключ реестра автозапуска");
            TestAssert.Equal("TariffGlow", AutostartService.ValueName, "Имя значения реестра");
            TestAssert.Equal(true, enabled, "Чекбокс «Автозапуск» включён после записи");
            TestAssert.True(result.Succeeded, "Успешная операция не содержит ошибки");
            TestAssert.Equal(null, result.ErrorMessage, "Текст ошибки отсутствует");
            TestAssert.Equal(
                "\"" + executablePath + "\"",
                registry.GetValue(AutostartService.ValueName),
                "В реестр записан путь к текущему .exe в кавычках");
            TestAssert.Equal(0, log.Count, "Ошибок в логе нет");
        }

        private static void DisablingDeletesRegistryValue()
        {
            FakeRunRegistry registry = new FakeRunRegistry();
            List<string> log = new List<string>();
            AutostartService service = CreateService(registry, log);
            registry.SetValue(AutostartService.ValueName, "\"C:\\Old\\TariffGlow.exe\"");

            AutostartOperationResult result = service.SetEnabled(false);
            bool enabled = result.IsEnabled;

            TestAssert.Equal(false, enabled, "Чекбокс «Автозапуск» выключен");
            TestAssert.True(result.Succeeded, "Выключение без ошибки");
            TestAssert.True(!registry.HasValue(AutostartService.ValueName), "Запись реестра удалена");
            TestAssert.Equal(false, service.SetEnabled(false).IsEnabled, "Повторное выключение без записи не ошибка");
            TestAssert.Equal(0, log.Count, "Ошибок в логе нет");
        }

        private static void StartupUpdatesPathOfMovedExecutable()
        {
            const string movedPath = @"D:\Tools\TariffGlow\TariffGlow.exe";
            FakeRunRegistry registry = new FakeRunRegistry();
            List<string> log = new List<string>();
            registry.SetValue(AutostartService.ValueName, "\"C:\\Old\\TariffGlow.exe\"");
            AutostartService service = CreateService(registry, log, movedPath);

            bool enabled = service.SynchronizeOnStartup();

            TestAssert.Equal(true, enabled, "Автозапуск остаётся включённым");
            TestAssert.Equal(
                "\"" + movedPath + "\"",
                registry.GetValue(AutostartService.ValueName),
                "Путь в реестре обновлён на текущий .exe в кавычках");
            TestAssert.Equal(0, log.Count, "Ошибок в логе нет");
        }

        private static void EnableWriteFailureRevertsAndLogs()
        {
            FakeRunRegistry registry = new FakeRunRegistry();
            registry.ThrowOnSet = true;
            List<string> log = new List<string>();
            AutostartService service = CreateService(registry, log);

            AutostartOperationResult result = service.SetEnabled(true);
            bool enabled = result.IsEnabled;

            TestAssert.Equal(false, enabled, "При ошибке записи чекбокс возвращается в выключенное состояние");
            TestAssert.True(!result.Succeeded, "Ошибка включения возвращается в результате");
            TestAssert.True(result.ErrorMessage.Contains("включить автозапуск"), "Результат объясняет ошибку включения: " + result.ErrorMessage);
            TestAssert.True(result.ErrorMessage.Contains("Нет доступа к реестру"), "Результат содержит причину ошибки: " + result.ErrorMessage);
            TestAssert.True(!registry.HasValue(AutostartService.ValueName), "Запись реестра не создана");
            TestAssert.Equal(1, log.Count, "Ошибка записана в лог");
            TestAssert.True(log[0].Contains("включить автозапуск"), "Лог объясняет ошибку включения: " + log[0]);
        }

        private static void DisableDeleteFailureKeepsEnabledAndLogs()
        {
            FakeRunRegistry registry = new FakeRunRegistry();
            registry.ThrowOnDelete = true;
            registry.SetValue(AutostartService.ValueName, "\"C:\\Old\\TariffGlow.exe\"");
            List<string> log = new List<string>();
            AutostartService service = CreateService(registry, log);

            AutostartOperationResult result = service.SetEnabled(false);
            bool enabled = result.IsEnabled;

            TestAssert.Equal(true, enabled, "При ошибке удаления чекбокс остаётся включённым");
            TestAssert.True(!result.Succeeded, "Ошибка выключения возвращается в результате");
            TestAssert.True(result.ErrorMessage.Contains("выключить автозапуск"), "Результат объясняет ошибку выключения: " + result.ErrorMessage);
            TestAssert.True(registry.HasValue(AutostartService.ValueName), "Запись реестра осталась");
            TestAssert.Equal(1, log.Count, "Ошибка записана в лог");
            TestAssert.True(log[0].Contains("выключить автозапуск"), "Лог объясняет ошибку выключения: " + log[0]);
        }

        private static void ReadFailureShowsDisabledAndLogs()
        {
            FakeRunRegistry registry = new FakeRunRegistry();
            registry.ThrowOnGet = true;
            List<string> log = new List<string>();
            AutostartService service = CreateService(registry, log);

            bool enabled = service.SynchronizeOnStartup();

            TestAssert.Equal(false, enabled, "При ошибке чтения состояние неизвестно — чекбокс выключен");
            TestAssert.Equal(0, registry.SetCalls, "Путь не записывается при ошибке чтения");
            TestAssert.Equal(1, log.Count, "Ошибка записана в лог");
            TestAssert.True(log[0].Contains("прочитать состояние автозапуска"), "Лог объясняет ошибку чтения: " + log[0]);
        }

        private static void StartupPathUpdateFailureKeepsEnabledAndLogs()
        {
            FakeRunRegistry registry = new FakeRunRegistry();
            List<string> log = new List<string>();
            registry.SetValue(AutostartService.ValueName, "\"C:\\Old\\TariffGlow.exe\"");
            registry.ThrowOnSet = true;
            AutostartService service = CreateService(registry, log);

            bool enabled = service.SynchronizeOnStartup();

            TestAssert.Equal(true, enabled, "Запись есть — автозапуск остаётся включённым");
            TestAssert.Equal(
                "\"C:\\Old\\TariffGlow.exe\"",
                registry.GetValue(AutostartService.ValueName),
                "Старая запись не изменилась при ошибке обновления");
            TestAssert.Equal(1, log.Count, "Ошибка записана в лог");
            TestAssert.True(log[0].Contains("обновить путь автозапуска"), "Лог объясняет ошибку обновления: " + log[0]);
        }

        private static void AutostartCheckboxHitAreaCoversBoxAndLabel()
        {
            CheckboxLayout autostart = WidgetLayout.AutostartCheckbox(1f);
            RectangleF box = autostart.Box;
            RectangleF label = autostart.LabelBounds;
            RectangleF hit = autostart.HitBounds;

            TestAssert.True(box.Width > 0f && box.Height > 0f, "Квадратик «Автозапуск» имеет размер");
            TestAssert.True(label.Left >= box.Right, "Подпись «Автозапуск» справа от квадратика");
            TestAssert.True(box.Top == label.Top + 4f, "Подпись выровнена по квадратику");
            TestAssert.True(hit.Contains(box), "Хит-область включает квадратик");
            TestAssert.True(hit.Contains(label), "Хит-область включает подпись");
            TestAssert.True(hit.Left >= 0f && hit.Right <= WidgetLayout.LogicalWidth, "Хит-область внутри окна по ширине");
            TestAssert.True(hit.Top >= 0f && hit.Bottom <= WidgetLayout.LogicalHeight, "Хит-область внутри окна по высоте");

            TestAssert.Equal(
                WidgetControl.Autostart,
                WidgetLayout.HitTest(1f, (int)(box.Left + box.Width / 2f), (int)(box.Top + box.Height / 2f)),
                "Клик по квадратику «Автозапуск» попадает в чекбокс");
            TestAssert.Equal(
                WidgetControl.Autostart,
                WidgetLayout.HitTest(1f, (int)(label.Left + label.Width / 2f), (int)(label.Top + label.Height / 2f)),
                "Клик по подписи «Автозапуск» равнозначен клику по квадратику");

            RectangleF utcHit = WidgetLayout.UtcCheckbox(1f).HitBounds;
            TestAssert.True(!utcHit.IntersectsWith(hit), "Хит-области «UTC» и «Автозапуск» не пересекаются");
            TestAssert.True(hit.Top == utcHit.Top && hit.Bottom == utcHit.Bottom, "Чекбоксы на одной строке");

            CheckboxLayout scaled = WidgetLayout.AutostartCheckbox(1.5f);
            TestAssert.Equal(
                WidgetControl.Autostart,
                WidgetLayout.HitTest(1.5f, (int)(scaled.HitBounds.Left + scaled.HitBounds.Width / 2f), (int)(scaled.HitBounds.Top + scaled.HitBounds.Height / 2f)),
                "Хит-область «Автозапуск» масштабируется вместе с окном");
        }

        private static void ControlsDoNotStartWindowDrag()
        {
            RectangleF close = WidgetLayout.CloseButtonBounds(1f);
            RectangleF theme = WidgetLayout.ThemeButtonBounds(1f);
            RectangleF utc = WidgetLayout.UtcCheckbox(1f).HitBounds;
            RectangleF autostart = WidgetLayout.AutostartCheckbox(1f).HitBounds;

            TestAssert.True(
                WidgetLayout.IsOverControl(1f, (int)(close.Left + close.Width / 2f), (int)(close.Top + close.Height / 2f)),
                "Крестик — элемент управления");
            TestAssert.True(
                WidgetLayout.IsOverControl(1f, (int)(theme.Left + theme.Width / 2f), (int)(theme.Top + theme.Height / 2f)),
                "Кнопка темы — элемент управления");
            TestAssert.True(
                WidgetLayout.IsOverControl(1f, (int)(utc.Left + utc.Width / 2f), (int)(utc.Top + utc.Height / 2f)),
                "Чекбокс «UTC» — элемент управления");
            TestAssert.True(
                WidgetLayout.IsOverControl(1f, (int)(autostart.Left + autostart.Width / 2f), (int)(autostart.Top + autostart.Height / 2f)),
                "Чекбокс «Автозапуск» — элемент управления");
            TestAssert.True(
                !WidgetLayout.IsOverControl(1f, 170, 100),
                "Фон окна не является элементом управления и остаётся областью перетаскивания");
        }

        private static void CheckboxLabelsAreReadableInAllThemes()
        {
            foreach (WidgetTheme theme in TestFiles.CreateThemes())
            {
                WidgetThemePalette palette = WidgetThemePalette.For(theme);
                double contrast = ContrastRatio(palette.PrimaryText, palette.OpaqueBackground);
                TestAssert.True(
                    contrast >= 4.5,
                    "Контраст подписи чекбокса в теме " + theme + " не меньше 4.5: " + contrast.ToString("0.00"));
            }
        }

        private static double ContrastRatio(System.Drawing.Color first, System.Drawing.Color second)
        {
            double lighter = Math.Max(RelativeLuminance(first), RelativeLuminance(second));
            double darker = Math.Min(RelativeLuminance(first), RelativeLuminance(second));
            return (lighter + 0.05) / (darker + 0.05);
        }

        private static double RelativeLuminance(System.Drawing.Color color)
        {
            return 0.2126 * LinearChannel(color.R) + 0.7152 * LinearChannel(color.G) + 0.0722 * LinearChannel(color.B);
        }

        private static double LinearChannel(byte channel)
        {
            double value = channel / 255.0;
            return value <= 0.03928 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        private static AutostartService CreateService(
            FakeRunRegistry registry,
            List<string> log,
            string executablePath = @"C:\Apps\TariffGlow.exe")
        {
            return new AutostartService(registry, executablePath, log.Add);
        }

        private sealed class FakeRunRegistry : IRunRegistry
        {
            private readonly Dictionary<string, string> _values =
                new Dictionary<string, string>(StringComparer.Ordinal);

            public bool ThrowOnGet;
            public bool ThrowOnSet;
            public bool ThrowOnDelete;
            public int SetCalls;

            public string GetValue(string valueName)
            {
                if (ThrowOnGet)
                {
                    throw new UnauthorizedAccessException("Нет доступа к реестру.");
                }

                string value;
                return _values.TryGetValue(valueName, out value) ? value : null;
            }

            public void SetValue(string valueName, string value)
            {
                SetCalls++;
                if (ThrowOnSet)
                {
                    throw new UnauthorizedAccessException("Нет доступа к реестру.");
                }

                _values[valueName] = value;
            }

            public void DeleteValue(string valueName)
            {
                if (ThrowOnDelete)
                {
                    throw new UnauthorizedAccessException("Нет доступа к реестру.");
                }

                _values.Remove(valueName);
            }

            public bool HasValue(string valueName)
            {
                return _values.ContainsKey(valueName);
            }
        }
    }
}
