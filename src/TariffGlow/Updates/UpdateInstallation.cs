using System;
using System.IO;

namespace TariffGlow.Updates
{
    /// <summary>
    /// Определяет, запущена ли установленная или портативная версия.
    /// Установленная версия живёт в «LocalAppData\Programs\TariffGlow»;
    /// остальные расположения считаются портативными.
    /// </summary>
    public static class UpdateInstallation
    {
        public const string ApplicationFolderName = "TariffGlow";
        public const string ExecutableName = "TariffGlow.exe";

        public static string GetDefaultExecutablePath(string localAppDataRoot)
        {
            if (string.IsNullOrEmpty(localAppDataRoot))
            {
                throw new ArgumentException("Не задана папка LocalAppData.", "localAppDataRoot");
            }

            return Path.Combine(
                localAppDataRoot,
                "Programs",
                ApplicationFolderName,
                ExecutableName);
        }

        public static UpdateMode Detect(string executablePath)
        {
            return Detect(
                executablePath,
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
        }

        public static UpdateMode Detect(string executablePath, string localAppDataRoot)
        {
            if (string.IsNullOrEmpty(executablePath))
            {
                throw new ArgumentException("Не задан путь к исполняемому файлу.", "executablePath");
            }

            string installedPath = GetDefaultExecutablePath(localAppDataRoot);
            string fullExecutable = Path.GetFullPath(executablePath);
            string fullInstalled = Path.GetFullPath(installedPath);
            return string.Equals(fullExecutable, fullInstalled, StringComparison.OrdinalIgnoreCase)
                ? UpdateMode.Installed
                : UpdateMode.Portable;
        }
    }
}
