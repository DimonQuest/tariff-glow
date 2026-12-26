using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace DeepSeekWorkTime.Infrastructure
{
    /// <summary>
    /// Тихое дописывание событий в app.log. Ошибки самого лога не должны мешать виджету.
    /// </summary>
    internal static class AppLog
    {
        private static readonly object Gate = new object();

        public static void Write(string message)
        {
            if (message == null)
            {
                return;
            }

            try
            {
                lock (Gate)
                {
                    Directory.CreateDirectory(AppPaths.DataDirectory);
                    string line = DateTimeOffset.Now.ToString(
                        "yyyy-MM-dd HH:mm:ss zzz",
                        CultureInfo.InvariantCulture) + " " + message + Environment.NewLine;
                    File.AppendAllText(AppPaths.LogFilePath, line, new UTF8Encoding(false));
                }
            }
            catch (Exception)
            {
            }
        }

        public static void Error(string message, Exception exception)
        {
            Write(message + (exception == null ? string.Empty : ": " + exception.Message));
        }
    }
}
