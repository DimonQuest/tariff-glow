using System;
using System.Drawing;

namespace DeepSeekWorkTime.UI
{
    /// <summary>
    /// Тема оформления карточки виджета. Тёмная используется по умолчанию.
    /// </summary>
    public enum WidgetTheme
    {
        Dark,
        Light,
        Transparent
    }

    /// <summary>
    /// Палитра темы. Фон прозрачной темы имеет альфа-канал 191 (75% непрозрачности),
    /// остальные цвета текста и акцентов берутся из тёмной палитры.
    /// </summary>
    internal sealed class WidgetThemePalette
    {
        private WidgetThemePalette(
            Color background,
            Color primaryText,
            Color mutedText,
            Color cheapTimeColor,
            Color expensiveTimeColor)
        {
            Background = background;
            PrimaryText = primaryText;
            MutedText = mutedText;
            CheapTimeColor = cheapTimeColor;
            ExpensiveTimeColor = expensiveTimeColor;
        }

        public Color Background { get; private set; }
        public Color PrimaryText { get; private set; }
        public Color MutedText { get; private set; }
        public Color CheapTimeColor { get; private set; }
        public Color ExpensiveTimeColor { get; private set; }

        /// <summary>
        /// Тот же фон, но полностью непрозрачный: используется как основа для
        /// смешивания цветов элементов управления, чтобы они не просвечивали.
        /// </summary>
        public Color OpaqueBackground
        {
            get { return Color.FromArgb(255, Background.R, Background.G, Background.B); }
        }

        public static WidgetThemePalette For(WidgetTheme theme)
        {
            return WidgetThemeCatalog.Get(theme, "theme").Palette;
        }

        internal static WidgetThemePalette Create(
            Color background,
            Color primaryText,
            Color mutedText,
            Color cheapTimeColor,
            Color expensiveTimeColor)
        {
            return new WidgetThemePalette(
                background,
                primaryText,
                mutedText,
                cheapTimeColor,
                expensiveTimeColor);
        }
    }

    /// <summary>
    /// Единая запись темы: следующая тема, значок и подсказка кнопки,
    /// значение для settings.json и палитра. Все правила темы берут данные
    /// из этой таблицы, а не из повторяющихся switch.
    /// </summary>
    internal sealed class WidgetThemeDefinition
    {
        public WidgetTheme Theme { get; private set; }
        public WidgetTheme Next { get; private set; }
        public string NextIcon { get; private set; }
        public string NextTooltip { get; private set; }
        public string StorageValue { get; private set; }
        public WidgetThemePalette Palette { get; private set; }

        public WidgetThemeDefinition(
            WidgetTheme theme,
            WidgetTheme next,
            string nextIcon,
            string nextTooltip,
            string storageValue,
            WidgetThemePalette palette)
        {
            Theme = theme;
            Next = next;
            NextIcon = nextIcon;
            NextTooltip = nextTooltip;
            StorageValue = storageValue;
            Palette = palette;
        }
    }

    /// <summary>
    /// Единственный источник данных о темах: палитры и правила переключения.
    /// </summary>
    internal static class WidgetThemeCatalog
    {
        private static readonly WidgetThemePalette DarkPalette = WidgetThemePalette.Create(
            Color.FromArgb(255, 0x12, 0x17, 0x1D),
            Color.FromArgb(255, 0xEA, 0xF0, 0xF7),
            Color.FromArgb(255, 0x8B, 0x99, 0xAA),
            Color.FromArgb(255, 0x3D, 0xE0, 0x8A),
            Color.FromArgb(255, 0xFF, 0x6B, 0x6E));

        private static readonly WidgetThemePalette LightPalette = WidgetThemePalette.Create(
            Color.FromArgb(255, 0xF4, 0xF6, 0xF9),
            Color.FromArgb(255, 0x17, 0x21, 0x2B),
            Color.FromArgb(255, 0x5B, 0x68, 0x78),
            Color.FromArgb(255, 0x0B, 0x7A, 0x55),
            Color.FromArgb(255, 0xC9, 0x2A, 0x2A));

        private static readonly WidgetThemePalette TransparentPalette = WidgetThemePalette.Create(
            Color.FromArgb(191, 0x12, 0x17, 0x1D),
            Color.FromArgb(255, 0xEA, 0xF0, 0xF7),
            Color.FromArgb(255, 0x8B, 0x99, 0xAA),
            Color.FromArgb(255, 0x3D, 0xE0, 0x8A),
            Color.FromArgb(255, 0xFF, 0x6B, 0x6E));

        private static readonly WidgetThemeDefinition[] Definitions = new WidgetThemeDefinition[]
        {
            new WidgetThemeDefinition(
                WidgetTheme.Dark,
                WidgetTheme.Light,
                "☀",
                "Следующая тема: светлая",
                "dark",
                DarkPalette),
            new WidgetThemeDefinition(
                WidgetTheme.Light,
                WidgetTheme.Transparent,
                "◐",
                "Следующая тема: прозрачная",
                "light",
                LightPalette),
            new WidgetThemeDefinition(
                WidgetTheme.Transparent,
                WidgetTheme.Dark,
                "☾",
                "Следующая тема: тёмная",
                "transparent",
                TransparentPalette)
        };

        public static WidgetThemeDefinition Get(WidgetTheme theme, string parameterName)
        {
            int index = (int)theme;
            if (index < 0 || index >= Definitions.Length || Definitions[index].Theme != theme)
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }

            return Definitions[index];
        }

        public static WidgetTheme ParseOrDefault(string value, WidgetTheme fallback)
        {
            foreach (WidgetThemeDefinition definition in Definitions)
            {
                if (string.Equals(definition.StorageValue, value, StringComparison.OrdinalIgnoreCase))
                {
                    return definition.Theme;
                }
            }

            return fallback;
        }
    }

    /// <summary>
    /// Чистые правила переключения и подписей кнопки темы.
    /// </summary>
    public static class WidgetThemeRules
    {
        public static WidgetTheme Next(WidgetTheme current)
        {
            return WidgetThemeCatalog.Get(current, "current").Next;
        }

        public static string NextIcon(WidgetTheme current)
        {
            return WidgetThemeCatalog.Get(current, "current").NextIcon;
        }

        public static string NextTooltip(WidgetTheme current)
        {
            return WidgetThemeCatalog.Get(current, "current").NextTooltip;
        }

        public static string ToStorageValue(WidgetTheme theme)
        {
            return WidgetThemeCatalog.Get(theme, "theme").StorageValue;
        }

        public static WidgetTheme Parse(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return WidgetTheme.Dark;
            }

            return WidgetThemeCatalog.ParseOrDefault(value.Trim(), WidgetTheme.Dark);
        }
    }
}
