using System;
using Microsoft.Win32;

namespace DeepSeekWorkTime.Infrastructure
{
    /// <summary>
    /// Реальная запись автозапуска в HKCU\Software\Microsoft\Windows\CurrentVersion\Run.
    /// Доступ к HKCU не требует прав администратора.
    /// </summary>
    public sealed class WindowsRunRegistry : IRunRegistry
    {
        public string GetValue(string valueName)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AutostartService.RunKeyPath, false))
            {
                if (key == null)
                {
                    return null;
                }

                object value = key.GetValue(
                    valueName,
                    null,
                    RegistryValueOptions.DoNotExpandEnvironmentNames);
                return value as string;
            }
        }

        public void SetValue(string valueName, string value)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(AutostartService.RunKeyPath))
            {
                if (key == null)
                {
                    throw new InvalidOperationException("Не удалось открыть ключ реестра автозапуска.");
                }

                key.SetValue(valueName, value, RegistryValueKind.String);
            }
        }

        public void DeleteValue(string valueName)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AutostartService.RunKeyPath, true))
            {
                if (key == null)
                {
                    return;
                }

                key.DeleteValue(valueName, false);
            }
        }
    }
}
