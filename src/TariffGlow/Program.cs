using System;
using System.Threading;
using System.Windows.Forms;
using TariffGlow.Infrastructure;
using TariffGlow.UI;
using TariffGlow.Updates;

namespace TariffGlow
{
    internal static class Program
    {
        private const string SingleInstanceMutexName = @"Local\TariffGlow.SingleInstance";

        [STAThread]
        private static void Main(string[] args)
        {
            if (UpdateApplier.IsApplyCommand(args))
            {
                ApplyUpdate(args);
                return;
            }

            using (SingleInstanceGuard guard = new SingleInstanceGuard(SingleInstanceMutexName))
            {
                if (!guard.IsFirstInstance)
                {
                    ActivateExistingInstance();
                    return;
                }

                EnablePerMonitorDpiAwareness();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new WidgetForm());
            }
        }

        private static void ApplyUpdate(string[] args)
        {
            UpdateApplyResult result = UpdateApplier.Run(args, AppLog.Write);
            if (result.Succeeded)
            {
                return;
            }

            string text =
                "Не удалось применить обновление TariffGlow." +
                Environment.NewLine + Environment.NewLine +
                result.ErrorMessage;
            if (result.TargetPath != null)
            {
                text += Environment.NewLine + Environment.NewLine +
                    "Приложение будет запущено повторно.";
            }

            MessageBox.Show(
                text,
                "TariffGlow — обновление",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            UpdateApplier.TryStartTarget(result.TargetPath);
            Environment.ExitCode = 1;
        }

        private static void ActivateExistingInstance()
        {
            IntPtr window = IntPtr.Zero;
            for (int attempt = 0; attempt < 20 && window == IntPtr.Zero; attempt++)
            {
                window = NativeMethods.FindWindow(null, WidgetForm.WindowTitle);
                if (window == IntPtr.Zero)
                {
                    Thread.Sleep(100);
                }
            }

            if (window == IntPtr.Zero)
            {
                return;
            }

            NativeMethods.ShowWindow(window, NativeMethods.SwRestore);
            NativeMethods.SetForegroundWindow(window);
        }

        private static void EnablePerMonitorDpiAwareness()
        {
            try
            {
                NativeMethods.SetProcessDpiAwarenessContext(
                    NativeMethods.DpiAwarenessContextPerMonitorAwareV2);
            }
            catch (EntryPointNotFoundException)
            {
                try
                {
                    NativeMethods.SetProcessDPIAware();
                }
                catch (EntryPointNotFoundException)
                {
                }
                catch (DllNotFoundException)
                {
                }
            }
            catch (DllNotFoundException)
            {
            }
        }
    }
}
