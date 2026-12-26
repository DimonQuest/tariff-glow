using System;

namespace DeepSeekWorkTime.Infrastructure
{
    /// <summary>
    /// Шов доступа к реестру автозапуска. Позволяет проверить логику
    /// автозапуска без реального реестра Windows.
    /// </summary>
    public interface IRunRegistry
    {
        /// <summary>Возвращает значение или null, если записи нет.</summary>
        string GetValue(string valueName);

        /// <summary>Создаёт или перезаписывает строковое значение.</summary>
        void SetValue(string valueName, string value);

        /// <summary>Удаляет значение; отсутствие записи не является ошибкой.</summary>
        void DeleteValue(string valueName);
    }

    /// <summary>
    /// Автозапуск DeepSeek WorkTime при входе в Windows через запись в
    /// HKCU\Software\Microsoft\Windows\CurrentVersion\Run. Ошибки реестра
    /// пишутся в лог и не роняют приложение.
    /// </summary>
    public sealed class AutostartService
    {
        public const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string ValueName = "DeepSeek WorkTime";

        private readonly IRunRegistry _registry;
        private readonly string _executablePath;
        private readonly Action<string> _log;

        public AutostartService(IRunRegistry registry, string executablePath, Action<string> log)
        {
            if (registry == null)
            {
                throw new ArgumentNullException("registry");
            }

            if (string.IsNullOrEmpty(executablePath))
            {
                throw new ArgumentException("Не задан путь к исполняемому файлу.", "executablePath");
            }

            if (log == null)
            {
                throw new ArgumentNullException("log");
            }

            _registry = registry;
            _executablePath = executablePath;
            _log = log;
        }

        public bool SynchronizeOnStartup()
        {
            string current;
            try
            {
                current = _registry.GetValue(ValueName);
            }
            catch (Exception exception)
            {
                SafeLog("Не удалось прочитать состояние автозапуска: " + exception.Message);
                return false;
            }

            if (string.IsNullOrEmpty(current))
            {
                return false;
            }

            try
            {
                _registry.SetValue(ValueName, QuoteExecutablePath(_executablePath));
            }
            catch (Exception exception)
            {
                SafeLog("Не удалось обновить путь автозапуска: " + exception.Message);
            }

            return true;
        }

        /// <summary>
        /// Включает или выключает автозапуск. Возвращает состояние, которое
        /// должен показать чекбокс: при ошибке реестра — прежнее состояние.
        /// </summary>
        public bool SetEnabled(bool enabled)
        {
            if (enabled)
            {
                try
                {
                    _registry.SetValue(ValueName, QuoteExecutablePath(_executablePath));
                    return true;
                }
                catch (Exception exception)
                {
                    SafeLog("Не удалось включить автозапуск: " + exception.Message);
                    return false;
                }
            }

            try
            {
                _registry.DeleteValue(ValueName);
                return false;
            }
            catch (Exception exception)
            {
                SafeLog("Не удалось выключить автозапуск: " + exception.Message);
                return true;
            }
        }

        public static string QuoteExecutablePath(string executablePath)
        {
            if (string.IsNullOrEmpty(executablePath))
            {
                throw new ArgumentException("Не задан путь к исполняемому файлу.", "executablePath");
            }

            return "\"" + executablePath + "\"";
        }

        private void SafeLog(string message)
        {
            try
            {
                _log(message);
            }
            catch (Exception)
            {
            }
        }
    }
}
