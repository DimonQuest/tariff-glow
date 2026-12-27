using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace TariffGlow.Updates
{
    /// <summary>
    /// Способ поставки приложения: установленная версия обновляется установщиком,
    /// портативная — заменой исполняемого файла.
    /// </summary>
    public enum UpdateMode
    {
        Installed,
        Portable
    }

    public sealed class UpdateAsset
    {
        public string Name { get; private set; }
        public string Url { get; private set; }
        public string Sha256 { get; private set; }

        public UpdateAsset(string name, string url, string sha256)
        {
            Name = name;
            Url = url;
            Sha256 = sha256;
        }
    }

    public sealed class UpdateManifest
    {
        public Version Version { get; private set; }
        public string VersionText { get; private set; }
        public UpdateAsset Installer { get; private set; }
        public UpdateAsset Portable { get; private set; }

        public UpdateManifest(
            Version version,
            string versionText,
            UpdateAsset installer,
            UpdateAsset portable)
        {
            Version = version;
            VersionText = versionText;
            Installer = installer;
            Portable = portable;
        }
    }

    public sealed class UpdateCandidate
    {
        public Version Version { get; private set; }
        public string VersionText { get; private set; }
        public UpdateAsset Asset { get; private set; }
        public UpdateMode Mode { get; private set; }

        public UpdateCandidate(Version version, UpdateAsset asset, UpdateMode mode)
        {
            Version = version;
            VersionText = UpdateVersionParser.ToDisplay(version);
            Asset = asset;
            Mode = mode;
        }
    }

    public sealed class UpdateManifestException : Exception
    {
        public UpdateManifestException(string message)
            : base(message)
        {
        }

        public UpdateManifestException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }

    /// <summary>
    /// Разбор latest.json из GitHub Release. Манифест содержит версию,
    /// ссылки на установщик и portable-exe и SHA-256 этих файлов.
    /// </summary>
    public static class UpdateManifestParser
    {
        public static UpdateManifest Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new UpdateManifestException("Пустой манифест обновления.");
            }

            ManifestJson model;
            try
            {
                using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                {
                    DataContractJsonSerializer serializer =
                        new DataContractJsonSerializer(typeof(ManifestJson));
                    model = serializer.ReadObject(stream) as ManifestJson;
                }
            }
            catch (Exception exception)
            {
                throw new UpdateManifestException(
                    "Некорректный манифест обновления: " + exception.Message,
                    exception);
            }

            if (model == null)
            {
                throw new UpdateManifestException("Манифест обновления не содержит объекта.");
            }

            Version version;
            if (!UpdateVersionParser.TryParseTag(model.Version, out version))
            {
                throw new UpdateManifestException("В манифесте нет корректной версии.");
            }

            UpdateAsset installer = ParseAsset(model.Installer, "installer");
            UpdateAsset portable = ParseAsset(model.Portable, "portable");
            return new UpdateManifest(
                version,
                UpdateVersionParser.ToDisplay(version),
                installer,
                portable);
        }

        private static UpdateAsset ParseAsset(AssetJson asset, string fieldName)
        {
            if (asset == null)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(asset.Name))
            {
                throw new UpdateManifestException(
                    "В манифесте не указано имя файла в поле " + fieldName + ".");
            }

            if (asset.Name.IndexOf(Path.DirectorySeparatorChar) >= 0 ||
                asset.Name.IndexOf(Path.AltDirectorySeparatorChar) >= 0 ||
                asset.Name != Path.GetFileName(asset.Name))
            {
                throw new UpdateManifestException(
                    "Имя файла в поле " + fieldName + " содержит путь.");
            }

            if (string.IsNullOrWhiteSpace(asset.Url))
            {
                throw new UpdateManifestException(
                    "В манифесте не указана ссылка в поле " + fieldName + ".");
            }

            if (!IsChecksum(asset.Sha256))
            {
                throw new UpdateManifestException(
                    "В манифесте нет корректной SHA-256 в поле " + fieldName + ".");
            }

            return new UpdateAsset(
                asset.Name,
                asset.Url,
                asset.Sha256.Trim().ToLowerInvariant());
        }

        private static bool IsChecksum(string value)
        {
            if (value == null || value.Trim().Length != 64)
            {
                return false;
            }

            string trimmed = value.Trim();
            for (int index = 0; index < trimmed.Length; index++)
            {
                char character = trimmed[index];
                bool isDigit = character >= '0' && character <= '9';
                bool isHex = (character >= 'a' && character <= 'f') ||
                    (character >= 'A' && character <= 'F');
                if (!isDigit && !isHex)
                {
                    return false;
                }
            }

            return true;
        }

        [DataContract]
        private sealed class ManifestJson
        {
            [DataMember(Name = "version")]
            public string Version { get; set; }

            [DataMember(Name = "installer")]
            public AssetJson Installer { get; set; }

            [DataMember(Name = "portable")]
            public AssetJson Portable { get; set; }
        }

        [DataContract]
        private sealed class AssetJson
        {
            [DataMember(Name = "name")]
            public string Name { get; set; }

            [DataMember(Name = "url")]
            public string Url { get; set; }

            [DataMember(Name = "sha256")]
            public string Sha256 { get; set; }
        }
    }
}
