using System;
using System.IO;

namespace TariffGlow.Updates
{
    /// <summary>
    /// Проверка latest.json, выбор файла под текущий способ поставки и
    /// загрузка с проверкой SHA-256 и Authenticode-подписи SignPath Foundation.
    /// </summary>
    public sealed class UpdateService
    {
        public const string DefaultManifestUrl =
            "https://github.com/DimonQuest/tariff-glow/releases/latest/download/latest.json";

        private readonly string _manifestUrl;
        private readonly Version _currentVersion;
        private readonly UpdateMode _mode;
        private readonly Func<string, string> _fetchText;
        private readonly Action<string, string> _download;
        private readonly Func<string, UpdateTrustResult> _verifySignature;
        private readonly string _updateDirectory;

        public UpdateService(
            string manifestUrl,
            Version currentVersion,
            UpdateMode mode,
            Func<string, string> fetchText,
            Action<string, string> download,
            Func<string, UpdateTrustResult> verifySignature,
            string updateDirectory)
        {
            if (!UpdateHttp.IsHttpsUrl(manifestUrl))
            {
                throw new ArgumentException("Ссылка на манифест должна быть HTTPS.", "manifestUrl");
            }

            if (currentVersion == null)
            {
                throw new ArgumentNullException("currentVersion");
            }

            if (fetchText == null)
            {
                throw new ArgumentNullException("fetchText");
            }

            if (download == null)
            {
                throw new ArgumentNullException("download");
            }

            if (verifySignature == null)
            {
                throw new ArgumentNullException("verifySignature");
            }

            if (string.IsNullOrEmpty(updateDirectory))
            {
                throw new ArgumentException("Не задана папка обновлений.", "updateDirectory");
            }

            _manifestUrl = manifestUrl;
            _currentVersion = UpdateVersionParser.Normalize(currentVersion);
            _mode = mode;
            _fetchText = fetchText;
            _download = download;
            _verifySignature = verifySignature;
            _updateDirectory = updateDirectory;
        }

        public UpdateMode Mode
        {
            get { return _mode; }
        }

        public UpdateCandidate Check()
        {
            string json = _fetchText(_manifestUrl);
            UpdateManifest manifest = UpdateManifestParser.Parse(json);
            if (manifest.Version.CompareTo(_currentVersion) <= 0)
            {
                return null;
            }

            UpdateAsset asset = _mode == UpdateMode.Installed
                ? manifest.Installer
                : manifest.Portable;
            if (asset == null)
            {
                throw new UpdateManifestException(
                    _mode == UpdateMode.Installed
                        ? "В манифесте нет ссылки на установщик."
                        : "В манифесте нет ссылки на portable-версию.");
            }

            if (!UpdateHttp.IsHttpsUrl(asset.Url))
            {
                throw new UpdateManifestException(
                    "Ссылка на файл обновления должна быть HTTPS.");
            }

            return new UpdateCandidate(manifest.Version, asset, _mode);
        }

        public string DownloadAndVerify(UpdateCandidate candidate)
        {
            if (candidate == null)
            {
                throw new ArgumentNullException("candidate");
            }

            string fileName = Path.GetFileName(candidate.Asset.Name);
            if (string.IsNullOrEmpty(fileName) ||
                fileName != candidate.Asset.Name ||
                fileName.IndexOf(Path.DirectorySeparatorChar) >= 0 ||
                fileName.IndexOf(Path.AltDirectorySeparatorChar) >= 0)
            {
                throw new InvalidDataException("Некорректное имя файла обновления.");
            }

            Directory.CreateDirectory(_updateDirectory);
            string targetPath = Path.Combine(
                _updateDirectory,
                "TariffGlow-update-" + candidate.VersionText + "-" + fileName);
            TryDelete(targetPath);

            try
            {
                _download(candidate.Asset.Url, targetPath);
                if (!File.Exists(targetPath))
                {
                    throw new IOException("Загрузчик не создал файл обновления.");
                }

                string actualHash = UpdateHash.ComputeFileSha256(targetPath);
                if (!UpdateHash.EqualsSha256(candidate.Asset.Sha256, actualHash))
                {
                    throw new InvalidDataException(
                        "SHA-256 скачанного файла не совпадает с манифестом.");
                }

                UpdateTrustResult trust = _verifySignature(targetPath);
                if (trust == null || !trust.IsValid)
                {
                    throw new InvalidOperationException(
                        "Подпись обновления не прошла проверку" +
                        (trust == null || string.IsNullOrEmpty(trust.Message)
                            ? "."
                            : ": " + trust.Message));
                }

                return targetPath;
            }
            catch
            {
                TryDelete(targetPath);
                throw;
            }
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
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
