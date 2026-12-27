using System;
using System.Collections.Generic;
using System.IO;
using TariffGlow.Infrastructure;

namespace TariffGlow.Tests
{
    internal static class AutostartPathTests
    {
        private const string TempPath = @"C:\Users\User\AppData\Local\Temp";
        private const string DownloadsPath = @"C:\Users\User\Downloads";

        public static void Register(List<TestCase> tests)
        {
            tests.Add(new TestCase(
                "Автозапуск разрешён для постоянной папки на фиксированном диске",
                StableFixedPathIsAllowed));
            tests.Add(new TestCase(
                "Автозапуск запрещён для временной папки",
                TemporaryFolderIsRejected));
            tests.Add(new TestCase(
                "Автозапуск запрещён для папки загрузок",
                DownloadsFolderIsRejected));
            tests.Add(new TestCase(
                "Автозапуск запрещён для съёмного диска",
                RemovableDriveIsRejected));
            tests.Add(new TestCase(
                "Автозапуск запрещён для сетевого диска и UNC-пути",
                NetworkDriveIsRejected));
            tests.Add(new TestCase(
                "Автозапуск запрещён для неподходящего типа диска",
                UnsupportedDriveIsRejected));
            tests.Add(new TestCase(
                "Проверка пути не путает похожие имена папок",
                SimilarFolderNamesAreAllowed));
            tests.Add(new TestCase(
                "Проверка пути нормализует относительные сегменты и регистр",
                PathIsNormalized));
            tests.Add(new TestCase(
                "Пустой путь к exe отклоняется",
                EmptyPathIsRejected));
        }

        private static void StableFixedPathIsAllowed()
        {
            AutostartPathCheck check = AutostartPathPolicy.Check(
                @"C:\Apps\TariffGlow\TariffGlow.exe",
                TempPath,
                DownloadsPath,
                DriveType.Fixed);

            TestAssert.True(check.IsAllowed, "Постоянный путь разрешён");
            TestAssert.Equal(AutostartPathIssue.None, check.Issue, "Причина отсутствует");
            TestAssert.Equal(null, check.Message, "Сообщения об ошибке нет");
        }

        private static void TemporaryFolderIsRejected()
        {
            AutostartPathCheck check = AutostartPathPolicy.Check(
                @"C:\Users\User\AppData\Local\Temp\TariffGlow\TariffGlow.exe",
                TempPath,
                DownloadsPath,
                DriveType.Fixed);

            TestAssert.True(!check.IsAllowed, "Временная папка запрещена");
            TestAssert.Equal(AutostartPathIssue.TemporaryFolder, check.Issue, "Причина — временная папка");
            TestAssert.True(check.Message.Contains("временной папки"), "Сообщение объясняет причину: " + check.Message);
        }

        private static void DownloadsFolderIsRejected()
        {
            AutostartPathCheck check = AutostartPathPolicy.Check(
                @"c:\users\user\downloads\TariffGlow.exe",
                TempPath,
                DownloadsPath,
                DriveType.Fixed);

            TestAssert.True(!check.IsAllowed, "Папка загрузок запрещена");
            TestAssert.Equal(AutostartPathIssue.DownloadsFolder, check.Issue, "Причина — папка загрузок");
            TestAssert.True(check.Message.Contains("загрузок"), "Сообщение объясняет причину: " + check.Message);
        }

        private static void RemovableDriveIsRejected()
        {
            AutostartPathCheck check = AutostartPathPolicy.Check(
                @"E:\Apps\TariffGlow\TariffGlow.exe",
                TempPath,
                DownloadsPath,
                DriveType.Removable);

            TestAssert.True(!check.IsAllowed, "Съёмный диск запрещён");
            TestAssert.Equal(AutostartPathIssue.RemovableDrive, check.Issue, "Причина — съёмный диск");
            TestAssert.True(check.Message.Contains("съёмного диска"), "Сообщение объясняет причину: " + check.Message);
        }

        private static void NetworkDriveIsRejected()
        {
            AutostartPathCheck mapped = AutostartPathPolicy.Check(
                @"X:\Apps\TariffGlow\TariffGlow.exe",
                TempPath,
                DownloadsPath,
                DriveType.Network);
            TestAssert.True(!mapped.IsAllowed, "Сетевой диск запрещён");
            TestAssert.Equal(AutostartPathIssue.NetworkDrive, mapped.Issue, "Причина — сетевой диск");

            AutostartPathCheck unc = AutostartPathPolicy.Check(
                @"\\server\share\TariffGlow\TariffGlow.exe",
                TempPath,
                DownloadsPath,
                DriveType.Fixed);
            TestAssert.True(!unc.IsAllowed, "UNC-путь запрещён независимо от переданного типа диска");
            TestAssert.Equal(AutostartPathIssue.NetworkDrive, unc.Issue, "Причина — UNC-путь");
        }

        private static void UnsupportedDriveIsRejected()
        {
            AutostartPathCheck check = AutostartPathPolicy.Check(
                @"D:\Apps\TariffGlow\TariffGlow.exe",
                TempPath,
                DownloadsPath,
                DriveType.CDRom);

            TestAssert.True(!check.IsAllowed, "Неподходящий диск запрещён");
            TestAssert.Equal(AutostartPathIssue.UnsupportedDrive, check.Issue, "Причина — тип диска");
            TestAssert.True(check.Message.Contains("ненадёжного расположения"), "Сообщение объясняет причину: " + check.Message);
        }

        private static void SimilarFolderNamesAreAllowed()
        {
            AutostartPathCheck check = AutostartPathPolicy.Check(
                @"C:\Apps\TempTools\TariffGlow.exe",
                TempPath,
                DownloadsPath,
                DriveType.Fixed);

            TestAssert.True(check.IsAllowed, "Похожее имя папки не считается временной папкой");
        }

        private static void PathIsNormalized()
        {
            AutostartPathCheck check = AutostartPathPolicy.Check(
                @"C:\Apps\TariffGlow\..\TariffGlow\TariffGlow.exe",
                TempPath,
                DownloadsPath,
                DriveType.Fixed);

            TestAssert.True(check.IsAllowed, "Относительный сегмент нормализован");
            TestAssert.Equal(AutostartPathIssue.None, check.Issue, "Причина отсутствует");
        }

        private static void EmptyPathIsRejected()
        {
            TestAssert.Throws<ArgumentException>(
                delegate
                {
                    AutostartPathPolicy.Check(
                        "   ",
                        TempPath,
                        DownloadsPath,
                        DriveType.Fixed);
                },
                "Пустой путь к exe должен отклоняться");
        }
    }
}
