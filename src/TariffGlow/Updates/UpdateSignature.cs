using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace TariffGlow.Updates
{
    public sealed class UpdateTrustResult
    {
        public bool IsValid { get; private set; }
        public string Message { get; private set; }

        private UpdateTrustResult(bool isValid, string message)
        {
            IsValid = isValid;
            Message = message;
        }

        public static UpdateTrustResult Success
        {
            get { return new UpdateTrustResult(true, "Подпись действительна."); }
        }

        public static UpdateTrustResult Fail(string message)
        {
            return new UpdateTrustResult(
                false,
                string.IsNullOrEmpty(message) ? "Подпись недействительна." : message);
        }
    }

    /// <summary>
    /// Проверка Authenticode-подписи через WinVerifyTrust и сертификата
    /// SignPath Foundation. Подписанные SignPath файлы имеют владельца
    /// «SIGNPATH FOUNDATION»; издатель SignPath Foundation выдаёт сертификат
    /// для OSS-проектов.
    /// </summary>
    public static class AuthenticodeSignatureVerifier
    {
        private const int WtdUiNone = 2;
        private const int WtdRevokeNone = 0;
        private const int WtdChoiceFile = 1;
        private const int WtdStateActionIgnore = 0;

        private static readonly Guid WinTrustActionGenericVerifyV2 =
            new Guid("00AAC56B-CD44-11D0-8CC2-00C04FC295EE");

        public static UpdateTrustResult Verify(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
            {
                return UpdateTrustResult.Fail("Не задан путь к файлу обновления.");
            }

            string fullPath;
            try
            {
                fullPath = System.IO.Path.GetFullPath(filePath);
                if (!System.IO.File.Exists(fullPath))
                {
                    return UpdateTrustResult.Fail("Файл обновления не найден.");
                }
            }
            catch (Exception exception)
            {
                return UpdateTrustResult.Fail(
                    "Не удалось проверить путь к файлу обновления: " + exception.Message);
            }

            IntPtr filePathPointer = IntPtr.Zero;
            IntPtr fileInfoPointer = IntPtr.Zero;
            try
            {
                // Сначала читаем сертификат подписи без WinVerifyTrust. Это
                // отсекает неподписанные файлы и чужих издателей, не показывая
                // системных диалогов, и только затем проверяем цепочку доверия.
                using (X509Certificate2 certificate =
                    new X509Certificate2(X509Certificate.CreateFromSignedFile(fullPath)))
                {
                    string subject = certificate.Subject ?? string.Empty;
                    if (subject.IndexOf(
                        "SIGNPATH FOUNDATION",
                        StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        return UpdateTrustResult.Fail(
                            "Файл подписан не сертификатом SignPath Foundation.");
                    }
                }

                filePathPointer = Marshal.StringToHGlobalUni(fullPath);
                WinTrustFileInfo fileInfo = new WinTrustFileInfo();
                fileInfo.cbStruct = (uint)Marshal.SizeOf(typeof(WinTrustFileInfo));
                fileInfo.FilePath = filePathPointer;
                fileInfo.hFile = IntPtr.Zero;
                fileInfo.dwFlags = 0;

                fileInfoPointer = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(WinTrustFileInfo)));
                Marshal.StructureToPtr(fileInfo, fileInfoPointer, false);

                WinTrustData trustData = new WinTrustData();
                trustData.cbStruct = (uint)Marshal.SizeOf(typeof(WinTrustData));
                trustData.dwUIChoice = WtdUiNone;
                trustData.fdwRevocationChecks = WtdRevokeNone;
                trustData.dwUnionChoice = WtdChoiceFile;
                trustData.pFile = fileInfoPointer;
                trustData.dwStateAction = WtdStateActionIgnore;
                trustData.hWVTStateData = IntPtr.Zero;
                trustData.pwszURLReference = IntPtr.Zero;
                trustData.dwProvFlags = 0;
                trustData.dwUIContext = 0;
                trustData.pSignatureSettings = IntPtr.Zero;

                Guid action = WinTrustActionGenericVerifyV2;
                int result = WinVerifyTrust(IntPtr.Zero, ref action, ref trustData);
                if (result != 0)
                {
                    return UpdateTrustResult.Fail(
                        "Authenticode-подпись не прошла проверку (0x" +
                        result.ToString("X8") + ").");
                }

                return UpdateTrustResult.Success;
            }
            catch (CryptographicException exception)
            {
                return UpdateTrustResult.Fail(
                    "Файл обновления не подписан или подпись повреждена: " + exception.Message);
            }
            catch (Exception exception)
            {
                return UpdateTrustResult.Fail(
                    "Не удалось проверить подпись обновления: " + exception.Message);
            }
            finally
            {
                if (fileInfoPointer != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(fileInfoPointer);
                }

                if (filePathPointer != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(filePathPointer);
                }
            }
        }

        [DllImport("wintrust.dll", ExactSpelling = true, PreserveSig = true)]
        private static extern int WinVerifyTrust(
            IntPtr hwnd,
            ref Guid pgActionID,
            ref WinTrustData pWVTData);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WinTrustFileInfo
        {
            public uint cbStruct;
            public IntPtr FilePath;
            public IntPtr hFile;
            public uint dwFlags;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WinTrustData
        {
            public uint cbStruct;
            public uint dwUIChoice;
            public uint fdwRevocationChecks;
            public uint dwUnionChoice;
            public IntPtr pFile;
            public uint dwStateAction;
            public IntPtr hWVTStateData;
            public IntPtr pwszURLReference;
            public uint dwProvFlags;
            public uint dwUIContext;
            public IntPtr pSignatureSettings;
        }
    }
}
