using System;
using System.Windows.Forms;
using DeepSeekWorkTime.UI;

namespace DeepSeekWorkTime
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            EnablePerMonitorDpiAwareness();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new WidgetForm());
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
