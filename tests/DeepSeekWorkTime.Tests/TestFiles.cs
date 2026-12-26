using System;
using System.IO;
using DeepSeekWorkTime.Infrastructure;
using DeepSeekWorkTime.UI;

namespace DeepSeekWorkTime.Tests
{
    internal static class TestFiles
    {
        public static string ReadFixture(string name)
        {
            return File.ReadAllText(FindFixturePath(name));
        }

        public static AppPaths CreatePaths(string root)
        {
            return new AppPaths(root);
        }

        public static string SettingsFile(string root)
        {
            return CreatePaths(root).SettingsFilePath;
        }

        public static string HolidayCacheFile(string root, int year)
        {
            return CreatePaths(root).HolidayCacheFilePath(year);
        }

        public static WidgetTheme[] CreateThemes()
        {
            return new WidgetTheme[]
            {
                WidgetTheme.Dark,
                WidgetTheme.Light,
                WidgetTheme.Transparent
            };
        }

        public static TempDirectory CreateTempDirectory()
        {
            string path = Path.Combine(
                Path.GetTempPath(),
                "DeepSeekWorkTimeTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return new TempDirectory(path);
        }

        private static string FindFixturePath(string name)
        {
            string directory = AppDomain.CurrentDomain.BaseDirectory;
            for (int depth = 0; depth < 8 && !string.IsNullOrEmpty(directory); depth++)
            {
                string candidate = Path.Combine(
                    directory,
                    "tests",
                    "DeepSeekWorkTime.Tests",
                    "Fixtures",
                    name);

                if (File.Exists(candidate))
                {
                    return candidate;
                }

                DirectoryInfo parent = Directory.GetParent(directory);
                directory = parent == null ? null : parent.FullName;
            }

            throw new FileNotFoundException("Не найдена фикстура: " + name);
        }
    }

    internal sealed class TempDirectory : IDisposable
    {
        public string Path { get; private set; }

        public TempDirectory(string path)
        {
            Path = path;
        }

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(Path))
                {
                    Directory.Delete(Path, true);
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
