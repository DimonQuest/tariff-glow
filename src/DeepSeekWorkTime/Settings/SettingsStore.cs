using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using DeepSeekWorkTime.Infrastructure;

namespace DeepSeekWorkTime.Settings
{
    /// <summary>
    /// Чтение и запись settings.json в папке данных приложения.
    /// Отсутствующий или повреждённый файл не должен ломать запуск виджета.
    /// </summary>
    public sealed class SettingsStore
    {
        private readonly string _filePath;

        public SettingsStore(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
            {
                throw new ArgumentException("Не задан путь к файлу настроек.", "filePath");
            }

            _filePath = filePath;
        }

        public SettingsStore(AppPaths paths)
            : this(RequirePaths(paths).SettingsFilePath)
        {
        }

        public WidgetSettings Load()
        {
            if (!File.Exists(_filePath))
            {
                return new WidgetSettings();
            }

            try
            {
                string json = File.ReadAllText(_filePath, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return new WidgetSettings();
                }

                using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(WidgetSettings));
                    WidgetSettings settings = serializer.ReadObject(stream) as WidgetSettings;
                    if (settings == null)
                    {
                        return new WidgetSettings();
                    }

                    // Нормализуем тему, чтобы отсутствующее или неизвестное значение
                    // сохранялось как тёмная тема по умолчанию.
                    settings.Theme = settings.Theme;
                    return settings;
                }
            }
            catch (Exception exception)
            {
                if (!IsStorageFailure(exception))
                {
                    throw;
                }

                return new WidgetSettings();
            }
        }

        public bool TrySave(WidgetSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException("settings");
            }

            try
            {
                AtomicFile.Write(_filePath, delegate(Stream stream)
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(WidgetSettings));
                    serializer.WriteObject(stream, settings);
                });
                return true;
            }
            catch (Exception exception)
            {
                if (!IsStorageFailure(exception))
                {
                    throw;
                }

                return false;
            }
        }

        private static bool IsStorageFailure(Exception exception)
        {
            return exception is SerializationException ||
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is NotSupportedException ||
                exception is ArgumentException;
        }

        private static AppPaths RequirePaths(AppPaths paths)
        {
            if (paths == null)
            {
                throw new ArgumentNullException("paths");
            }

            return paths;
        }
    }
}
