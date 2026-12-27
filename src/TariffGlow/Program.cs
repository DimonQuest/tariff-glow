using System;
using System.Threading;
using System.Windows.Forms;
using TariffGlow.Infrastructure;
using TariffGlow.UI;

namespace TariffGlow
{
    internal static class Program
    {
        private const string SingleInstanceMutexName = @"Local\TariffGlow.SingleInstance";

        [STAThread]
        private static void Main()
        {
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
