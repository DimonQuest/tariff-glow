using System;
using System.IO;

namespace DeepSeekWorkTime.Infrastructure
{
    /// <summary>
    /// Общие пути пользовательских данных приложения в LocalAppData.
    /// </summary>
    internal static class AppPaths
    {
        public const string FolderName = "DeepSeek WorkTime";
        public const string LogFileName = "app.log";

        public static string DataDirectory
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    FolderName);
            }
        }

        public static string LogFilePath
        {
            get { return Path.Combine(DataDirectory, LogFileName); }
        }
    }
}
