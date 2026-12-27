using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using TariffGlow.UI;
using TariffGlow.Updates;

namespace TariffGlow.Tests
{
    internal static class UpdateTests
    {
        private const string HashOfAbc =
            "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
        private const string HashOfDef =
            "cb8379ac2098aa165029e3938cf8718f3b3b0c6e4b3c4e3e0b0b5b4f4f0c6be1";

        public static void Register(List<TestCase> tests)
        {
            tests.Add(new TestCase(
                "Тег v1.2.3 нормализуется в версию 1.2.3",
                VersionTagIsParsed));
            tests.Add(new TestCase(
                "Манифест обновления разбирается и содержит installer и portable",
                ManifestIsParsed));
            tests.Add(new TestCase(
                "Лишние поля latest.json, включая schema, не мешают разбору",
                ExtraManifestFieldsAreIgnored));
            tests.Add(new TestCase(
                "Некорректный манифест обновления отклоняется",
                InvalidManifestIsRejected));
            tests.Add(new TestCase(
                "Сервис выбирает установщик для установленной версии и exe для портативной",
                ServiceSelectsAssetForMode));
            tests.Add(new TestCase(
                "Сервис не предлагает обновление для той же или более старой версии",
                NoUpdateForSameOrOlderVersion));
            tests.Add(new TestCase(
                "Сервис отклоняет HTTP-ссылку и отсутствующий asset",
                ServiceRejectsInsecureOrMissingAsset));
            tests.Add(new TestCase(
                "SHA-256 файла считается и сравнивается без учёта регистра",
                Sha256IsComputedAndCompared));
            tests.Add(new TestCase(
                "DownloadAndVerify загружает файл, проверяет SHA-256 и подпись",
                DownloadAndVerifySucceeds));
            tests.Add(new TestCase(
                "DownloadAndVerify удаляет файл при неверной SHA-256",
                BadHashIsRejectedAndFileDeleted));
            tests.Add(new TestCase(
                "DownloadAndVerify удаляет файл при неверной подписи",
                BadSignatureIsRejectedAndFileDeleted));
            tests.Add(new TestCase(
                "UpdateInstallation различает установленную и портативную версии",
                InstallationModeIsDetected));
            tests.Add(new TestCase(
                "Уведомление об обновлении перехватывает клик только когда видимо",
                UpdateNoticeHitTestDependsOnVisibility));
            tests.Add(new TestCase(
                "Уведомление об обновлении находится внутри окна и не перекрывает элементы",
                UpdateNoticeBoundsAreSafe));
            tests.Add(new TestCase(
                "План обновления сохраняется и читается обратно",
                UpdatePlanRoundTrip));
            tests.Add(new TestCase(
                "UpdateScheduler передаёт найденное обновление и переживает ошибку",
                SchedulerReportsCandidateAndSwallowsNetworkError));
            tests.Add(new TestCase(
                "Неподписанный файл не проходит проверку Authenticode",
                UnsignedFileIsRejectedBySignatureVerifier));
            tests.Add(new TestCase(
                "Команда helper и некорректные аргументы обрабатываются предсказуемо",
                ApplyCommandIsRecognized));
        }

        private static void VersionTagIsParsed()
        {
            Version version;
            TestAssert.True(
                UpdateVersionParser.TryParseTag("v1.2.3", out version),
                "Тег v1.2.3 распознан");
            TestAssert.Equal(new Version(1, 2, 3, 0), version, "Версия нормализована до четырёх компонентов");
            TestAssert.Equal("1.2.3", UpdateVersionParser.ToDisplay(version), "Отображаемая версия");

            TestAssert.True(
                UpdateVersionParser.TryParseTag("1.2", out version),
                "Тег без ведущей v и без patch распознан");
            TestAssert.Equal("1.2.0", UpdateVersionParser.ToDisplay(version), "Версия 1.2 отображается как 1.2.0");

            TestAssert.True(!UpdateVersionParser.TryParseTag("v1.2.3-rc1", out version), "Prerelease-тег отклонён");
            TestAssert.True(!UpdateVersionParser.TryParseTag("release", out version), "Нечисловой тег отклонён");
            TestAssert.True(!UpdateVersionParser.TryParseTag("", out version), "Пустой тег отклонён");
        }

        private static void ManifestIsParsed()
        {
            UpdateManifest manifest = UpdateManifestParser.Parse(CreateManifest("1.0.1", HashOfAbc));

            TestAssert.Equal(new Version(1, 0, 1, 0), manifest.Version, "Версия из манифеста");
            TestAssert.Equal("1.0.1", manifest.VersionText, "Текст версии");
            TestAssert.Equal("TariffGlow-Setup-1.0.1.exe", manifest.Installer.Name, "Имя установщика");
            TestAssert.Equal("https://example.test/TariffGlow-Setup-1.0.1.exe", manifest.Installer.Url, "Ссылка установщика");
            TestAssert.Equal(HashOfAbc, manifest.Installer.Sha256, "SHA-256 установщика");
            TestAssert.Equal("TariffGlow.exe", manifest.Portable.Name, "Имя portable-exe");
        }

        private static void ExtraManifestFieldsAreIgnored()
        {
            string withSchema = "{\"schema\":1,\"unknown\":{\"future\":true}," +
                CreateManifest("1.0.1", HashOfAbc).Substring(1);
            UpdateManifest manifest = UpdateManifestParser.Parse(withSchema);

            TestAssert.Equal(new Version(1, 0, 1, 0), manifest.Version, "Версия при лишних полях");
            TestAssert.Equal("TariffGlow-Setup-1.0.1.exe", manifest.Installer.Name, "Установщик при лишних полях");
            TestAssert.Equal("TariffGlow.exe", manifest.Portable.Name, "Portable при лишних полях");
        }

        private static void InvalidManifestIsRejected()
        {
            TestAssert.Throws<UpdateManifestException>(
                delegate { UpdateManifestParser.Parse(""); },
                "Пустой манифест отклонён");
            TestAssert.Throws<UpdateManifestException>(
                delegate { UpdateManifestParser.Parse("{not json"); },
                "Битый JSON отклонён");
            TestAssert.Throws<UpdateManifestException>(
                delegate { UpdateManifestParser.Parse("{\"version\":\"nope\",\"installer\":null,\"portable\":null}"); },
                "Некорректная версия отклонена");
            TestAssert.Throws<UpdateManifestException>(
                delegate { UpdateManifestParser.Parse(CreateManifest("1.0.1", "not-a-hash")); },
                "Некорректная SHA-256 отклонена");
            TestAssert.Throws<UpdateManifestException>(
                delegate
                {
                    UpdateManifestParser.Parse(
                        "{\"version\":\"1.0.1\",\"installer\":{\"name\":\"..\\\\bad.exe\",\"url\":\"https://example.test/a\",\"sha256\":\"" +
                        HashOfAbc + "\"}}");
                },
                "Путь в имени файла отклонён");
        }

        private static void ServiceSelectsAssetForMode()
        {
            Func<string, string> fetch = delegate { return CreateManifest("1.0.1", HashOfAbc); };

            UpdateService installed = CreateService(UpdateMode.Installed, new Version(1, 0, 0), fetch);
            UpdateCandidate installedCandidate = installed.Check();
            TestAssert.Equal(UpdateMode.Installed, installedCandidate.Mode, "Установленная версия");
            TestAssert.Equal("TariffGlow-Setup-1.0.1.exe", installedCandidate.Asset.Name, "Выбран установщик");
            TestAssert.Equal("1.0.1", installedCandidate.VersionText, "Версия кандидата");

            UpdateService portable = CreateService(UpdateMode.Portable, new Version(1, 0, 0), fetch);
            UpdateCandidate portableCandidate = portable.Check();
            TestAssert.Equal(UpdateMode.Portable, portableCandidate.Mode, "Портативная версия");
            TestAssert.Equal("TariffGlow.exe", portableCandidate.Asset.Name, "Выбран portable-exe");
        }

        private static void NoUpdateForSameOrOlderVersion()
        {
            Func<string, string> fetch = delegate { return CreateManifest("1.0.0", HashOfAbc); };

            UpdateService same = CreateService(UpdateMode.Installed, new Version(1, 0, 0), fetch);
            TestAssert.Equal(null, same.Check(), "Та же версия не считается обновлением");

            UpdateService newer = CreateService(UpdateMode.Installed, new Version(1, 0, 5), fetch);
            TestAssert.Equal(null, newer.Check(), "Более старая версия не считается обновлением");
        }

        private static void ServiceRejectsInsecureOrMissingAsset()
        {
            string insecure = CreateManifest("1.0.1", HashOfAbc)
                .Replace("https://example.test/TariffGlow.exe", "http://example.test/TariffGlow.exe");
            UpdateService http = CreateService(
                UpdateMode.Portable,
                new Version(1, 0, 0),
                delegate { return insecure; });
            TestAssert.Throws<UpdateManifestException>(
                delegate { http.Check(); },
                "HTTP-ссылка на обновление отклонена");

            string noPortable =
                "{\"version\":\"1.0.1\",\"installer\":{\"name\":\"TariffGlow-Setup-1.0.1.exe\",\"url\":\"https://example.test/TariffGlow-Setup-1.0.1.exe\",\"sha256\":\"" +
                HashOfAbc + "\"},\"portable\":null}";
            UpdateService missing = CreateService(
                UpdateMode.Portable,
                new Version(1, 0, 0),
                delegate { return noPortable; });
            TestAssert.Throws<UpdateManifestException>(
                delegate { missing.Check(); },
                "Отсутствующий portable asset отклонён");
        }

        private static void Sha256IsComputedAndCompared()
        {
            using (TempDirectory temp = TestFiles.CreateTempDirectory())
            {
                string path = Path.Combine(temp.Path, "abc.bin");
                File.WriteAllBytes(path, Encoding.UTF8.GetBytes("abc"));

                TestAssert.Equal(HashOfAbc, UpdateHash.ComputeFileSha256(path), "SHA-256 файла abc");
                TestAssert.True(UpdateHash.EqualsSha256(HashOfAbc, HashOfAbc.ToUpperInvariant()), "Сравнение без учёта регистра");
                TestAssert.True(!UpdateHash.EqualsSha256(HashOfAbc, HashOfDef), "Разные хеши не равны");
            }
        }

        private static void DownloadAndVerifySucceeds()
        {
            using (TempDirectory temp = TestFiles.CreateTempDirectory())
            {
                string verifiedPath = null;
                UpdateService service = CreateService(
                    UpdateMode.Portable,
                    new Version(1, 0, 0),
                    delegate { return CreateManifest("1.0.1", HashOfAbc); },
                    delegate(string url, string path)
                    {
                        File.WriteAllBytes(path, Encoding.UTF8.GetBytes("abc"));
                    },
                    delegate(string path)
                    {
                        verifiedPath = path;
                        return UpdateTrustResult.Success;
                    },
                    Path.Combine(temp.Path, "updates"));

                UpdateCandidate candidate = service.Check();
                string downloaded = service.DownloadAndVerify(candidate);

                TestAssert.True(File.Exists(downloaded), "Файл обновления скачан");
                TestAssert.Equal("abc", File.ReadAllText(downloaded, Encoding.UTF8), "Содержимое файла обновления");
                TestAssert.Equal(downloaded, verifiedPath, "Проверка подписи передана скачанному файлу");
                TestAssert.True(
                    downloaded.EndsWith("TariffGlow-update-1.0.1-TariffGlow.exe", StringComparison.OrdinalIgnoreCase),
                    "Имя файла содержит версию и asset: " + downloaded);
            }
        }

        private static void BadHashIsRejectedAndFileDeleted()
        {
            using (TempDirectory temp = TestFiles.CreateTempDirectory())
            {
                string updatesDirectory = Path.Combine(temp.Path, "updates");
                UpdateService service = CreateService(
                    UpdateMode.Portable,
                    new Version(1, 0, 0),
                    delegate { return CreateManifest("1.0.1", string.Empty.PadLeft(64, '0')); },
                    delegate(string url, string path)
                    {
                        File.WriteAllBytes(path, Encoding.UTF8.GetBytes("abc"));
                    },
                    delegate { return UpdateTrustResult.Success; },
                    updatesDirectory);

                UpdateCandidate candidate = service.Check();
                TestAssert.Throws<InvalidDataException>(
                    delegate { service.DownloadAndVerify(candidate); },
                    "Неверная SHA-256 отклонена");
                AssertNoDownloadedFiles(updatesDirectory);
            }
        }

        private static void BadSignatureIsRejectedAndFileDeleted()
        {
            using (TempDirectory temp = TestFiles.CreateTempDirectory())
            {
                string updatesDirectory = Path.Combine(temp.Path, "updates");
                UpdateService service = CreateService(
                    UpdateMode.Portable,
                    new Version(1, 0, 0),
                    delegate { return CreateManifest("1.0.1", HashOfAbc); },
                    delegate(string url, string path)
                    {
                        File.WriteAllBytes(path, Encoding.UTF8.GetBytes("abc"));
                    },
                    delegate { return UpdateTrustResult.Fail("Подпись не от SignPath Foundation."); },
                    updatesDirectory);

                UpdateCandidate candidate = service.Check();
                TestAssert.Throws<InvalidOperationException>(
                    delegate { service.DownloadAndVerify(candidate); },
                    "Неверная подпись отклонена");
                AssertNoDownloadedFiles(updatesDirectory);
            }
        }

        private static void InstallationModeIsDetected()
        {
            string local = @"C:\Users\User\AppData\Local";
            string installed = UpdateInstallation.GetDefaultExecutablePath(local);

            TestAssert.Equal(
                UpdateMode.Installed,
                UpdateInstallation.Detect(installed, local),
                "Путь установщика определяется как установленная версия");
            TestAssert.Equal(
                UpdateMode.Portable,
                UpdateInstallation.Detect(@"D:\Apps\TariffGlow\TariffGlow.exe", local),
                "Постоянная папка вне установки — portable");
            TestAssert.Equal(
                UpdateMode.Portable,
                UpdateInstallation.Detect(@"C:\Users\User\AppData\Local\Programs\TariffGlow\Other.exe", local),
                "Другой exe в папке установки — portable");
        }

        private static void UpdateNoticeHitTestDependsOnVisibility()
        {
            RectangleF bounds = WidgetLayout.UpdateNoticeBounds(1f);
            int x = (int)bounds.Left + 4;
            int y = (int)bounds.Top + 4;

            TestAssert.Equal(
                WidgetControl.None,
                WidgetLayout.HitTest(1f, x, y),
                "Скрытое уведомление не перехватывает клик");
            TestAssert.Equal(
                WidgetControl.Update,
                WidgetLayout.HitTest(1f, x, y, true),
                "Видимое уведомление перехватывает клик");
            TestAssert.True(
                WidgetLayout.IsOverControl(1f, x, y, true),
                "Клик по уведомлению не начинает перетаскивание");
        }

        private static void UpdateNoticeBoundsAreSafe()
        {
            RectangleF bounds = WidgetLayout.UpdateNoticeBounds(1f);
            TestAssert.True(bounds.Left >= 0f && bounds.Right <= WidgetLayout.LogicalWidth, "Полоса уведомления внутри окна по ширине");
            TestAssert.True(bounds.Top >= 0f && bounds.Bottom <= WidgetLayout.LogicalHeight, "Полоса уведомления внутри окна по высоте");
            TestAssert.True(!bounds.IntersectsWith(WidgetLayout.AutostartCheckbox(1f).HitBounds), "Уведомление не перекрывает автозапуск");
            TestAssert.True(!bounds.IntersectsWith(WidgetLayout.UtcCheckbox(1f).HitBounds), "Уведомление не перекрывает UTC");
        }

        private static void UpdatePlanRoundTrip()
        {
            using (TempDirectory temp = TestFiles.CreateTempDirectory())
            {
                string path = Path.Combine(temp.Path, "apply.json");
                UpdatePlan plan = new UpdatePlan();
                plan.Mode = "portable";
                plan.ParentProcessId = 4321;
                plan.SourcePath = @"C:\Updates\TariffGlow.exe";
                plan.TargetPath = @"D:\Apps\TariffGlow\TariffGlow.exe";
                plan.Version = "1.0.1";
                plan.Sha256 = HashOfAbc;
                UpdatePlanStore.Write(path, plan);

                UpdatePlan loaded = UpdatePlanStore.Read(path);
                TestAssert.Equal("portable", loaded.Mode, "Режим плана");
                TestAssert.Equal(4321, loaded.ParentProcessId, "PID родителя");
                TestAssert.Equal(plan.SourcePath, loaded.SourcePath, "Источник");
                TestAssert.Equal(plan.TargetPath, loaded.TargetPath, "Цель");
                TestAssert.Equal("1.0.1", loaded.Version, "Версия");
                TestAssert.Equal(HashOfAbc, loaded.Sha256, "SHA-256");
            }
        }

        private static void SchedulerReportsCandidateAndSwallowsNetworkError()
        {
            UpdateAsset asset = new UpdateAsset("TariffGlow.exe", "https://example.test/TariffGlow.exe", HashOfAbc);
            UpdateCandidate candidate = new UpdateCandidate(new Version(1, 0, 1), asset, UpdateMode.Portable);
            UpdateCandidate reported = null;
            UpdateScheduler scheduler = new UpdateScheduler(
                delegate { return candidate; },
                delegate(UpdateCandidate value) { reported = value; },
                delegate { });
            scheduler.RefreshNow();
            TestAssert.Equal(candidate, reported, "Планировщик передал кандидата");

            string logged = null;
            UpdateScheduler failing = new UpdateScheduler(
                delegate { throw new IOException("нет сети"); },
                delegate { },
                delegate(string message) { logged = message; });
            failing.RefreshNow();
            TestAssert.True(logged != null && logged.Contains("нет сети"), "Ошибка проверки записана в лог: " + logged);
        }

        private static void UnsignedFileIsRejectedBySignatureVerifier()
        {
            using (TempDirectory temp = TestFiles.CreateTempDirectory())
            {
                string path = Path.Combine(temp.Path, "unsigned.bin");
                File.WriteAllText(path, "TariffGlow unsigned test file", Encoding.UTF8);

                UpdateTrustResult result = AuthenticodeSignatureVerifier.Verify(path);
                TestAssert.True(!result.IsValid, "Неподписанный файл не проходит проверку");
                TestAssert.True(!string.IsNullOrEmpty(result.Message), "Причина отказа подписи заполнена");
            }
        }

        private static void ApplyCommandIsRecognized()
        {
            TestAssert.True(
                UpdateApplier.IsApplyCommand(new string[] { "--apply-update", "plan.json" }),
                "Команда helper распознана");
            TestAssert.True(
                UpdateApplier.IsApplyCommand(new string[] { "--apply-update" }),
                "Некорректная команда helper всё равно переводит запуск в helper-режим");
            TestAssert.True(
                !UpdateApplier.IsApplyCommand(new string[] { "--other" }),
                "Обычный запуск не считается helper-режимом");

            UpdateApplyResult result = UpdateApplier.Run(
                new string[] { "--apply-update" },
                delegate { });
            TestAssert.True(!result.Succeeded, "Неполная команда helper завершается ошибкой");
            TestAssert.Equal(null, result.TargetPath, "Для неполной команды нет пути перезапуска");

            UpdateApplyResult fallback = UpdateApplier.Run(
                new string[]
                {
                    "--apply-update",
                    Path.Combine(Path.GetTempPath(), "missing-tariffglow-plan.json"),
                    @"C:\Apps\TariffGlow\TariffGlow.exe"
                },
                delegate { });
            TestAssert.True(!fallback.Succeeded, "Нечитаемый план завершается ошибкой");
            TestAssert.Equal(
                @"C:\Apps\TariffGlow\TariffGlow.exe",
                fallback.TargetPath,
                "При ошибке плана helper сохраняет путь для перезапуска");
        }

        private static UpdateService CreateService(
            UpdateMode mode,
            Version currentVersion,
            Func<string, string> fetch)
        {
            return CreateService(
                mode,
                currentVersion,
                fetch,
                delegate(string url, string path)
                {
                    File.WriteAllBytes(path, Encoding.UTF8.GetBytes("abc"));
                },
                delegate { return UpdateTrustResult.Success; },
                Path.Combine(Path.GetTempPath(), "TariffGlowUpdateTests-" + Guid.NewGuid().ToString("N")));
        }

        private static UpdateService CreateService(
            UpdateMode mode,
            Version currentVersion,
            Func<string, string> fetch,
            Action<string, string> download,
            Func<string, UpdateTrustResult> verify,
            string updatesDirectory)
        {
            return new UpdateService(
                "https://example.test/latest.json",
                currentVersion,
                mode,
                fetch,
                download,
                verify,
                updatesDirectory);
        }

        private static string CreateManifest(string version, string portableSha256)
        {
            return "{" +
                "\"version\":\"" + version + "\"," +
                "\"installer\":{\"name\":\"TariffGlow-Setup-" + version + ".exe\"," +
                "\"url\":\"https://example.test/TariffGlow-Setup-" + version + ".exe\"," +
                "\"sha256\":\"" + HashOfAbc + "\"}," +
                "\"portable\":{\"name\":\"TariffGlow.exe\"," +
                "\"url\":\"https://example.test/TariffGlow.exe\"," +
                "\"sha256\":\"" + portableSha256 + "\"}" +
                "}";
        }

        private static void AssertNoDownloadedFiles(string directory)
        {
            if (!Directory.Exists(directory))
            {
                return;
            }

            TestAssert.Equal(0, Directory.GetFiles(directory).Length, "Неудачная загрузка не оставляет файл");
        }
    }
}
