using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using TariffGlow.Infrastructure;

namespace TariffGlow.Updates
{
    public sealed class UpdateApplyResult
    {
        public bool Succeeded { get; private set; }
        public string ErrorMessage { get; private set; }
        public string TargetPath { get; private set; }

        private UpdateApplyResult(bool succeeded, string errorMessage, string targetPath)
        {
            Succeeded = succeeded;
            ErrorMessage = errorMessage;
            TargetPath = targetPath;
        }

        public static UpdateApplyResult Success(string targetPath)
        {
            return new UpdateApplyResult(true, null, targetPath);
        }

        public static UpdateApplyResult Fail(string message, string targetPath)
        {
            return new UpdateApplyResult(
                false,
                string.IsNullOrEmpty(message) ? "Не удалось применить обновление." : message,
                targetPath);
        }
    }

    /// <summary>
    /// Помощник обновления. Копия приложения запускается с параметром
    /// <c>--apply-update</c>, ждёт завершения основного процесса, проверяет
    /// скачанный файл и либо запускает установщик, либо заменяет portable-exe,
    /// после чего запускает новую версию.
    /// </summary>
    public static class UpdateApplier
    {
        public const string ApplySwitch = "--apply-update";
        private const int ParentWaitMilliseconds = 60000;
        private const int InstallerWaitMilliseconds = 600000;

        public static bool IsApplyCommand(string[] args)
        {
            return args != null &&
                args.Length > 0 &&
                string.Equals(args[0], ApplySwitch, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Создаёт helper-копию и план, затем запускает помощника. Основной
        /// процесс после успешного вызова должен закрыться.
        /// </summary>
        public static void Start(
            UpdateCandidate candidate,
            string sourcePath,
            UpdateMode mode,
            string currentExecutablePath,
            string updatesDirectory,
            Action<string> log)
        {
            if (candidate == null)
            {
                throw new ArgumentNullException("candidate");
            }

            if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
            {
                throw new FileNotFoundException("Файл обновления не найден.", sourcePath);
            }

            if (string.IsNullOrEmpty(currentExecutablePath) ||
                !File.Exists(currentExecutablePath))
            {
                throw new FileNotFoundException(
                    "Не найден исполняемый файл приложения.",
                    currentExecutablePath);
            }

            if (string.IsNullOrEmpty(updatesDirectory))
            {
                throw new ArgumentException("Не задана папка обновлений.", "updatesDirectory");
            }

            Directory.CreateDirectory(updatesDirectory);

            string helperPath = Path.Combine(
                updatesDirectory,
                "TariffGlow-updater-" + candidate.VersionText + ".exe");
            File.Copy(currentExecutablePath, helperPath, true);
            RemoveZoneIdentifier(helperPath);

            UpdatePlan plan = new UpdatePlan();
            plan.Mode = mode == UpdateMode.Installed ? "installer" : "portable";
            plan.ParentProcessId = Process.GetCurrentProcess().Id;
            plan.SourcePath = Path.GetFullPath(sourcePath);
            plan.TargetPath = Path.GetFullPath(currentExecutablePath);
            plan.Version = candidate.VersionText;
            plan.Sha256 = candidate.Asset.Sha256;

            string planPath = Path.Combine(
                updatesDirectory,
                "apply-" + candidate.VersionText + ".json");
            UpdatePlanStore.Write(planPath, plan);

            ProcessStartInfo startInfo = new ProcessStartInfo();
            startInfo.FileName = helperPath;
            startInfo.Arguments = ApplySwitch + " \"" + planPath + "\" \"" +
                plan.TargetPath + "\"";
            startInfo.UseShellExecute = false;
            startInfo.CreateNoWindow = true;
            startInfo.WorkingDirectory = updatesDirectory;
            Process helper = Process.Start(startInfo);
            if (helper == null)
            {
                throw new InvalidOperationException("Не удалось запустить помощник обновления.");
            }

            SafeLog.Write(
                log,
                "Запущен помощник обновления TariffGlow " + candidate.VersionText + ".");
        }

        public static UpdateApplyResult Run(string[] args, Action<string> log)
        {
            if (!IsApplyCommand(args) || (args.Length != 2 && args.Length != 3))
            {
                return UpdateApplyResult.Fail("Некорректная команда применения обновления.", null);
            }

            string fallbackTarget = args.Length == 3 ? args[2] : null;
            UpdatePlan plan;
            try
            {
                plan = UpdatePlanStore.Read(args[1]);
            }
            catch (Exception exception)
            {
                return UpdateApplyResult.Fail(
                    "Не удалось прочитать план обновления: " + exception.Message,
                    fallbackTarget);
            }

            if (plan == null)
            {
                return UpdateApplyResult.Fail("План обновления пуст.", fallbackTarget);
            }

            string targetPath = plan.TargetPath;
            if (string.IsNullOrEmpty(targetPath))
            {
                targetPath = fallbackTarget;
            }
            string mode = plan.Mode ?? string.Empty;
            if (!string.Equals(mode, "installer", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(mode, "portable", StringComparison.OrdinalIgnoreCase))
            {
                return UpdateApplyResult.Fail("Неизвестный способ установки обновления.", targetPath);
            }

            if (string.IsNullOrEmpty(plan.SourcePath) ||
                string.IsNullOrEmpty(plan.Sha256))
            {
                return UpdateApplyResult.Fail("План обновления неполон.", targetPath);
            }

            try
            {
                WaitForParent(plan.ParentProcessId, log);
            }
            catch (Exception exception)
            {
                return UpdateApplyResult.Fail(
                    "Основной процесс не завершился: " + exception.Message,
                    targetPath);
            }

            string verificationError;
            if (!VerifySource(plan.SourcePath, plan.Sha256, out verificationError))
            {
                return UpdateApplyResult.Fail(verificationError, targetPath);
            }

            bool isInstaller =
                string.Equals(mode, "installer", StringComparison.OrdinalIgnoreCase);
            SafeLog.Write(
                log,
                "Применение обновления TariffGlow " + (plan.Version ?? string.Empty) +
                " (" + (isInstaller ? "установщик" : "portable") + ").");

            if (isInstaller)
            {
                return ApplyInstaller(plan.SourcePath, targetPath, log);
            }

            return ApplyPortable(plan.SourcePath, targetPath, log);
        }

        /// <summary>
        /// Запускает установленную или обновлённую версию. Используется также
        /// после ошибки, чтобы пользователь не остался без виджета.
        /// </summary>
        public static void TryStartTarget(string targetPath)
        {
            if (string.IsNullOrEmpty(targetPath) || !File.Exists(targetPath))
            {
                return;
            }

            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo();
                startInfo.FileName = targetPath;
                startInfo.UseShellExecute = true;
                string directory = Path.GetDirectoryName(targetPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    startInfo.WorkingDirectory = directory;
                }

                Process.Start(startInfo);
            }
            catch (Exception)
            {
            }
        }

        private static bool VerifySource(string sourcePath, string expectedHash, out string error)
        {
            error = null;
            try
            {
                if (!File.Exists(sourcePath))
                {
                    error = "Файл обновления не найден: " + sourcePath;
                    return false;
                }

                string actualHash = UpdateHash.ComputeFileSha256(sourcePath);
                if (!UpdateHash.EqualsSha256(expectedHash, actualHash))
                {
                    error = "SHA-256 файла обновления не совпадает с планом.";
                    return false;
                }

                UpdateTrustResult trust = AuthenticodeSignatureVerifier.Verify(sourcePath);
                if (trust == null || !trust.IsValid)
                {
                    error = "Подпись обновления не прошла проверку: " +
                        (trust == null ? "нет результата проверки." : trust.Message);
                    return false;
                }

                return true;
            }
            catch (Exception exception)
            {
                error = "Не удалось проверить файл обновления: " + exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Удаляет Mark-of-the-Web у helper-копии. Само приложение уже
        /// запущено пользователем, а helper — его доверенная копия; без этого
        /// Windows может показать лишнее предупреждение при запуске помощника.
        /// </summary>
        internal static void RemoveZoneIdentifier(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
            {
                return;
            }

            DeleteFile(filePath + ":Zone.Identifier");
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool DeleteFile(string fileName);

        private static void WaitForParent(int parentProcessId, Action<string> log)
        {
            if (parentProcessId <= 0)
            {
                return;
            }

            Process parent;
            try
            {
                parent = Process.GetProcessById(parentProcessId);
            }
            catch (ArgumentException)
            {
                return;
            }

            using (parent)
            {
                if (!parent.WaitForExit(ParentWaitMilliseconds))
                {
                    throw new TimeoutException(
                        "Основной процесс не завершился за " +
                        (ParentWaitMilliseconds / 1000) + " с.");
                }
            }

            SafeLog.Write(log, "Основной процесс завершён, применяю обновление.");
        }

        private static UpdateApplyResult ApplyInstaller(
            string sourcePath,
            string targetPath,
            Action<string> log)
        {
            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo();
                startInfo.FileName = sourcePath;
                startInfo.Arguments = "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART";
                startInfo.UseShellExecute = false;
                startInfo.CreateNoWindow = true;
                startInfo.WorkingDirectory = Path.GetDirectoryName(sourcePath);

                using (Process installer = Process.Start(startInfo))
                {
                    if (installer == null)
                    {
                        return UpdateApplyResult.Fail(
                            "Не удалось запустить установщик обновления.",
                            targetPath);
                    }

                    if (!installer.WaitForExit(InstallerWaitMilliseconds))
                    {
                        return UpdateApplyResult.Fail(
                            "Установщик обновления не завершился вовремя.",
                            targetPath);
                    }

                    if (installer.ExitCode != 0)
                    {
                        return UpdateApplyResult.Fail(
                            "Установщик обновления завершился с кодом " +
                            installer.ExitCode + ".",
                            targetPath);
                    }
                }
            }
            catch (Exception exception)
            {
                return UpdateApplyResult.Fail(
                    "Не удалось запустить установщик обновления: " + exception.Message,
                    targetPath);
            }

            return StartAfterApply(targetPath, log);
        }

        private static UpdateApplyResult ApplyPortable(
            string sourcePath,
            string targetPath,
            Action<string> log)
        {
            string directory = Path.GetDirectoryName(targetPath);
            if (string.IsNullOrEmpty(directory))
            {
                return UpdateApplyResult.Fail(
                    "Не удалось определить папку приложения.",
                    targetPath);
            }

            string backupPath = targetPath + ".update-backup";
            try
            {
                if (File.Exists(backupPath))
                {
                    File.Delete(backupPath);
                }

                if (File.Exists(targetPath))
                {
                    File.Move(targetPath, backupPath);
                }

                try
                {
                    File.Copy(sourcePath, targetPath, false);
                }
                catch
                {
                    RestoreBackup(backupPath, targetPath);
                    throw;
                }

                UpdateApplyResult started = StartAfterApply(targetPath, log);
                if (!started.Succeeded)
                {
                    RestoreBackup(backupPath, targetPath);
                    return UpdateApplyResult.Fail(
                        started.ErrorMessage,
                        targetPath);
                }

                try
                {
                    if (File.Exists(backupPath))
                    {
                        File.Delete(backupPath);
                    }
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }

                return UpdateApplyResult.Success(targetPath);
            }
            catch (Exception exception)
            {
                return UpdateApplyResult.Fail(
                    "Не удалось заменить портативный файл: " + exception.Message,
                    targetPath);
            }
        }

        private static UpdateApplyResult StartAfterApply(string targetPath, Action<string> log)
        {
            if (string.IsNullOrEmpty(targetPath) || !File.Exists(targetPath))
            {
                return UpdateApplyResult.Fail(
                    "После обновления не найден исполняемый файл приложения.",
                    targetPath);
            }

            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo();
                startInfo.FileName = targetPath;
                startInfo.UseShellExecute = true;
                string directory = Path.GetDirectoryName(targetPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    startInfo.WorkingDirectory = directory;
                }

                Process newProcess = Process.Start(startInfo);
                if (newProcess == null)
                {
                    return UpdateApplyResult.Fail(
                        "Не удалось запустить новую версию приложения.",
                        targetPath);
                }

                SafeLog.Write(log, "Новая версия TariffGlow запущена.");
                return UpdateApplyResult.Success(targetPath);
            }
            catch (Exception exception)
            {
                return UpdateApplyResult.Fail(
                    "Не удалось запустить новую версию приложения: " + exception.Message,
                    targetPath);
            }
        }

        private static void RestoreBackup(string backupPath, string targetPath)
        {
            try
            {
                if (File.Exists(backupPath))
                {
                    if (File.Exists(targetPath))
                    {
                        File.Delete(targetPath);
                    }

                    File.Move(backupPath, targetPath);
                }
            }
            catch (Exception)
            {
            }
        }
    }
}
