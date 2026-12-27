using System;

namespace TariffGlow.Infrastructure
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
    /// Результат операции включения/выключения автозапуска. IsEnabled — состояние,
    /// которое нужно показать в чекбоксе; ErrorMessage заполнен при ошибке.
    /// </summary>
    public sealed class AutostartOperationResult
    {
        public AutostartOperationResult(bool isEnabled, string errorMessage)
        {
            IsEnabled = isEnabled;
            ErrorMessage = errorMessage;
        }

        public bool IsEnabled { get; private set; }
        public string ErrorMessage { get; private set; }

        public bool Succeeded
        {
            get { return ErrorMessage == null; }
        }
    }

    /// <summary>
    /// Автозапуск TariffGlow при входе в Windows через запись в
    /// HKCU\Software\Microsoft\Windows\CurrentVersion\Run. Ошибки реестра
    /// пишутся в лог и не роняют приложение.
    /// </summary>
    public sealed class AutostartService
    {
        public const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string ValueName = "TariffGlow";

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
                SafeLog.Write(_log, "Не удалось прочитать состояние автозапуска: " + exception.Message);
                return false;
            }

            if (string.IsNullOrEmpty(current))
            {
                return false;
            }

            string syncError;
            TryRegistryAction(
                delegate { _registry.SetValue(ValueName, QuoteExecutablePath(_executablePath)); },
                "Не удалось обновить путь автозапуска: ",
                out syncError);

            return true;
        }

        /// <summary>
        /// Включает или выключает автозапуск. Возвращает состояние, которое
        /// должен показать чекбокс, и текст ошибки для видимого сообщения.
        /// </summary>
        public AutostartOperationResult SetEnabled(bool enabled)
        {
            string error;
            if (enabled)
            {
                bool set = TryRegistryAction(
                    delegate { _registry.SetValue(ValueName, QuoteExecutablePath(_executablePath)); },
                    "Не удалось включить автозапуск: ",
                    out error);
                return new AutostartOperationResult(set, set ? null : error);
            }

            bool deleted = TryRegistryAction(
                delegate { _registry.DeleteValue(ValueName); },
                "Не удалось выключить автозапуск: ",
                out error);
            return new AutostartOperationResult(!deleted, deleted ? null : error);
        }

        public static string QuoteExecutablePath(string executablePath)
        {
            if (string.IsNullOrEmpty(executablePath))
            {
                throw new ArgumentException("Не задан путь к исполняемому файлу.", "executablePath");
            }

            return "\"" + executablePath + "\"";
        }

        private bool TryRegistryAction(Action action, string failurePrefix, out string error)
        {
            try
            {
                action();
                error = null;
                return true;
            }
            catch (Exception exception)
            {
                error = failurePrefix + exception.Message;
                SafeLog.Write(_log, error);
                return false;
            }
        }
    }
}
