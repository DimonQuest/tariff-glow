using System;
using System.IO;
using System.Text;

namespace DeepSeekWorkTime.Infrastructure
{
    /// <summary>
    /// Атомарная запись файла через временный <c>*.tmp</c>: сначала полностью
    /// пишется временный файл, затем он заменяет целевой. При ошибке временный
    /// файл удаляется, а целевой остаётся в прежнем состоянии.
    /// </summary>
    public static class AtomicFile
    {
        public static void Write(string path, Action<Stream> write)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("Не задан путь к файлу.", "path");
            }

            if (write == null)
            {
                throw new ArgumentNullException("write");
            }

            string temporaryPath = path + ".tmp";
            try
            {
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                using (FileStream stream = new FileStream(
                    temporaryPath,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.None))
                {
                    write(stream);
                }

                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                File.Move(temporaryPath, path);
            }
            catch
            {
                CleanupTemporary(temporaryPath);
                throw;
            }
        }

        public static void WriteAllText(string path, string contents, Encoding encoding)
        {
            if (contents == null)
            {
                throw new ArgumentNullException("contents");
            }

            if (encoding == null)
            {
                throw new ArgumentNullException("encoding");
            }

            Write(path, delegate(Stream stream)
            {
                using (StreamWriter writer = new StreamWriter(stream, encoding))
                {
                    writer.Write(contents);
                }
            });
        }

        private static void CleanupTemporary(string temporaryPath)
        {
            try
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
