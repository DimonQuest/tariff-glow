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
            catch (SerializationException)
            {
                return new WidgetSettings();
            }
            catch (IOException)
            {
                return new WidgetSettings();
            }
            catch (UnauthorizedAccessException)
            {
                return new WidgetSettings();
            }
            catch (NotSupportedException)
            {
                return new WidgetSettings();
            }
            catch (ArgumentException)
            {
                return new WidgetSettings();
            }
        }

        public bool TrySave(WidgetSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException("settings");
            }

            string tempPath = _filePath + ".tmp";
            try
            {
                string directory = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(WidgetSettings));
                using (FileStream stream = new FileStream(
                    tempPath,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.None))
                {
                    serializer.WriteObject(stream, settings);
                }

                if (File.Exists(_filePath))
                {
                    File.Delete(_filePath);
                }

                File.Move(tempPath, _filePath);
                return true;
            }
            catch (SerializationException)
            {
                CleanupTemp(tempPath);
                return false;
            }
            catch (IOException)
            {
                CleanupTemp(tempPath);
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                CleanupTemp(tempPath);
                return false;
            }
            catch (NotSupportedException)
            {
                CleanupTemp(tempPath);
                return false;
            }
            catch (ArgumentException)
            {
                CleanupTemp(tempPath);
                return false;
            }
        }

        private static void CleanupTemp(string tempPath)
        {
            try
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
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
