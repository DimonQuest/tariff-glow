using System;
using System.Globalization;
using System.IO;

namespace DeepSeekWorkTime.Settings
{
    /// <summary>
    /// Пути пользовательских данных приложения в LocalAppData.
    /// Общий для настроек, кэша Государственных праздников Китая и лога.
    /// </summary>
    public sealed class AppPaths
    {
        public const string AppFolderName = "DeepSeek WorkTime";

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

            _dataDirectory = Path.Combine(localAppDataRoot, AppFolderName);
        }

        public string DataDirectory
        {
            get { return _dataDirectory; }
        }

        public string SettingsFilePath
        {
            get { return Path.Combine(_dataDirectory, "settings.json"); }
        }

        public string HolidayCacheDirectory
        {
            get { return Path.Combine(_dataDirectory, "holidays"); }
        }

        public string LogFilePath
        {
            get { return Path.Combine(_dataDirectory, "app.log"); }
        }

        public string HolidayCacheFilePath(int year)
        {
            return Path.Combine(
                HolidayCacheDirectory,
                year.ToString(CultureInfo.InvariantCulture) + ".json");
        }
    }
}
