using System;

namespace TariffGlow.Updates
{
    /// <summary>
    /// Разбор тега релиза и нормализация версий до четырёх компонентов.
    /// Стабильные релизы используют тег вида <c>v1.2.3</c>.
    /// </summary>
    public static class UpdateVersionParser
    {
        public static bool TryParseTag(string tag, out Version version)
        {
            version = null;
            if (string.IsNullOrWhiteSpace(tag))
            {
                return false;
            }

            string value = tag.Trim();
            if (value.Length > 0 && (value[0] == 'v' || value[0] == 'V'))
            {
                value = value.Substring(1);
            }

            if (value.Length == 0 || value.IndexOf('-') >= 0 || value.IndexOf('+') >= 0)
            {
                return false;
            }

            Version parsed;
            if (!Version.TryParse(value, out parsed))
            {
                return false;
            }

            version = Normalize(parsed);
            return true;
        }

        public static Version Normalize(Version version)
        {
            if (version == null)
            {
                throw new ArgumentNullException("version");
            }

            return new Version(
                Math.Max(0, version.Major),
                Math.Max(0, version.Minor),
                Math.Max(0, version.Build),
                Math.Max(0, version.Revision));
        }

        public static string ToDisplay(Version version)
        {
            if (version == null)
            {
                throw new ArgumentNullException("version");
            }

            Version normalized = Normalize(version);
            return normalized.Revision > 0
                ? normalized.ToString(4)
                : normalized.ToString(3);
        }
    }
}
