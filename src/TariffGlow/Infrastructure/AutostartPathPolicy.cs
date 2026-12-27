using System;
using System.IO;
using System.Runtime.InteropServices;

namespace TariffGlow.Infrastructure
{
    /// <summary>
    /// Причина, по которой путь к исполняемому файлу не подходит для автозапуска.
    /// </summary>
    public enum AutostartPathIssue
    {
        None,
        TemporaryFolder,
        DownloadsFolder,
        RemovableDrive,
        NetworkDrive,
        UnsupportedDrive
    }

    public sealed class AutostartPathCheck
    {
        public bool IsAllowed
        {
            get { return Issue == AutostartPathIssue.None; }
        }

        public AutostartPathIssue Issue { get; private set; }
        public string Message { get; private set; }

        public AutostartPathCheck(AutostartPathIssue issue, string message)
        {
            Issue = issue;
            Message = message;
        }
    }

    /// <summary>
    /// Автозапуск привязан к абсолютному пути к exe. Временные папки, папка
    /// загрузок, съёмные и сетевые диски не годятся: после перезапуска запись
    /// может указывать на отсутствующий файл. Проверка чистая и тестируемая.
    /// </summary>
    public static class AutostartPathPolicy
    {
        public static AutostartPathCheck CheckCurrent(string executablePath)
        {
            string fullPath = Normalize(executablePath);
            return Check(
                fullPath,
                Path.GetTempPath(),
                KnownFolders.GetDownloadsPath(),
                GetDriveType(fullPath));
        }

        public static AutostartPathCheck Check(
            string executablePath,
            string temporaryPath,
            string downloadsPath,
            DriveType driveType)
        {
            string fullPath = Normalize(executablePath);

            if (IsUnderDirectory(fullPath, temporaryPath))
            {
                return new AutostartPathCheck(
                    AutostartPathIssue.TemporaryFolder,
                    "Автозапуск не включён: TariffGlow запущен из временной папки. Перенесите exe в постоянную папку и повторите.");
            }

            if (IsUnderDirectory(fullPath, downloadsPath))
            {
                return new AutostartPathCheck(
                    AutostartPathIssue.DownloadsFolder,
                    "Автозапуск не включён: TariffGlow запущен из папки загрузок. Перенесите exe в постоянную папку и повторите.");
            }

            if (fullPath.StartsWith(@"\\", StringComparison.Ordinal) || driveType == DriveType.Network)
            {
                return new AutostartPathCheck(
                    AutostartPathIssue.NetworkDrive,
                    "Автозапуск не включён: TariffGlow запущен с сетевого диска. Перенесите exe на локальный диск и повторите.");
            }

            if (driveType == DriveType.Removable)
            {
                return new AutostartPathCheck(
                    AutostartPathIssue.RemovableDrive,
                    "Автозапуск не включён: TariffGlow запущен со съёмного диска. Перенесите exe на локальный диск и повторите.");
            }

            if (driveType != DriveType.Fixed)
            {
                return new AutostartPathCheck(
                    AutostartPathIssue.UnsupportedDrive,
                    "Автозапуск не включён: TariffGlow запущен из ненадёжного расположения. Перенесите exe на локальный фиксированный диск и повторите.");
            }

            return new AutostartPathCheck(AutostartPathIssue.None, null);
        }

        private static string Normalize(string executablePath)
        {
            if (string.IsNullOrWhiteSpace(executablePath))
            {
                throw new ArgumentException("Не задан путь к исполняемому файлу.", "executablePath");
            }

            return Path.GetFullPath(executablePath);
        }

        private static bool IsUnderDirectory(string filePath, string directoryPath)
        {
            if (string.IsNullOrWhiteSpace(directoryPath))
            {
                return false;
            }

            string fullDirectory = Path.GetFullPath(directoryPath)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (filePath.Equals(fullDirectory, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return filePath.StartsWith(
                fullDirectory + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase);
        }

        private static DriveType GetDriveType(string fullPath)
        {
            try
            {
                string root = Path.GetPathRoot(fullPath);
                if (string.IsNullOrEmpty(root))
                {
                    return DriveType.Unknown;
                }

                if (root.StartsWith(@"\\", StringComparison.Ordinal))
                {
                    return DriveType.Network;
                }

                return new DriveInfo(root).DriveType;
            }
            catch (ArgumentException)
            {
                return DriveType.Unknown;
            }
            catch (IOException)
            {
                return DriveType.Unknown;
            }
            catch (UnauthorizedAccessException)
            {
                return DriveType.Unknown;
            }
        }
    }

    /// <summary>
    /// Получение папки загрузок через Known Folder API. При недоступности
    /// API используется стандартный путь внутри профиля пользователя.
    /// </summary>
    public static class KnownFolders
    {
        private static readonly Guid DownloadsFolderId =
            new Guid("374DE290-123F-4565-9164-39C4925E467B");

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHGetKnownFolderPath(
            ref Guid rfid,
            uint flags,
            IntPtr token,
            out IntPtr path);

        public static string GetDownloadsPath()
        {
            IntPtr path = IntPtr.Zero;
            Guid id = DownloadsFolderId;
            try
            {
                if (SHGetKnownFolderPath(ref id, 0, IntPtr.Zero, out path) == 0 &&
                    path != IntPtr.Zero)
                {
                    return Marshal.PtrToStringUni(path);
                }
            }
            catch (DllNotFoundException)
            {
            }
            catch (EntryPointNotFoundException)
            {
            }
            finally
            {
                if (path != IntPtr.Zero)
                {
                    Marshal.FreeCoTaskMem(path);
                }
            }

            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(profile))
            {
                return null;
            }

            return Path.Combine(profile, "Downloads");
        }
    }
}
