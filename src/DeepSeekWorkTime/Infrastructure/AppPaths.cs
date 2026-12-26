using System;
using System.Globalization;
using System.IO;

namespace DeepSeekWorkTime.Infrastructure
{
    /// <summary>
    /// Общие пути пользовательских данных приложения в LocalAppData:
    /// настройки, кэш Государственных праздников Китая и лог.
    /// </summary>
    public sealed class AppPaths
    {
        public const string FolderName = "DeepSeek WorkTime";
        public const string LogFileName = "app.log";
        public const string SettingsFileName = "settings.json";

        private readonly string _dataDirectory;

        public AppPaths()
            : this(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData))
        {
        }

        public AppPaths(string localAppDataRoot)
        {
            if (string.IsNullOrEmpty(localAppDataRoot))
            {
                throw new ArgumentException("Не задана папка LocalAppData.", "localAppDataRoot");
            }

            _dataDirectory = Path.Combine(localAppDataRoot, FolderName);
        }

        public string DataDirectory
        {
            get { return _dataDirectory; }
        }

        public string SettingsFilePath
        {
            get { return Path.Combine(_dataDirectory, SettingsFileName); }
        }

        public string LogFilePath
        {
            get { return Path.Combine(_dataDirectory, LogFileName); }
        }

        public string HolidayCacheFilePath(int year)
        {
            return Path.Combine(
                _dataDirectory,
                "holidays-" + year.ToString(CultureInfo.InvariantCulture) + ".json");
        }
    }
}
