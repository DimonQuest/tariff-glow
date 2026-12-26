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
    /// Чистые правила переключения и подписей кнопки темы.
    /// </summary>
    public static class WidgetThemeRules
    {
        public static WidgetTheme Next(WidgetTheme current)
        {
            switch (current)
            {
                case WidgetTheme.Dark:
                    return WidgetTheme.Light;
                case WidgetTheme.Light:
                    return WidgetTheme.Transparent;
                case WidgetTheme.Transparent:
                    return WidgetTheme.Dark;
                default:
                    throw new ArgumentOutOfRangeException("current");
            }
        }

        public static string NextIcon(WidgetTheme current)
        {
            switch (current)
            {
                case WidgetTheme.Dark:
                    return "☀";
                case WidgetTheme.Light:
                    return "◐";
                case WidgetTheme.Transparent:
                    return "☾";
                default:
                    throw new ArgumentOutOfRangeException("current");
            }
        }

        public static string NextTooltip(WidgetTheme current)
        {
            switch (current)
            {
                case WidgetTheme.Dark:
                    return "Следующая тема: светлая";
                case WidgetTheme.Light:
                    return "Следующая тема: прозрачная";
                case WidgetTheme.Transparent:
                    return "Следующая тема: тёмная";
                default:
                    throw new ArgumentOutOfRangeException("current");
            }
        }

        public static string ToStorageValue(WidgetTheme theme)
        {
            switch (theme)
            {
                case WidgetTheme.Dark:
                    return "dark";
                case WidgetTheme.Light:
                    return "light";
                case WidgetTheme.Transparent:
                    return "transparent";
                default:
                    throw new ArgumentOutOfRangeException("theme");
            }
        }

        public static WidgetTheme Parse(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return WidgetTheme.Dark;
            }

            string trimmed = value.Trim();
            if (string.Equals(trimmed, "light", StringComparison.OrdinalIgnoreCase))
            {
                return WidgetTheme.Light;
            }

            if (string.Equals(trimmed, "transparent", StringComparison.OrdinalIgnoreCase))
            {
                return WidgetTheme.Transparent;
            }

            return WidgetTheme.Dark;
        }
    }

    /// <summary>
    /// Палитра темы. Фон прозрачной темы имеет альфа-канал 191 (75% непрозрачности),
    /// остальные цвета текста и акцентов берутся из тёмной палитры.
    /// </summary>
    internal sealed class WidgetThemePalette
    {
        private static readonly WidgetThemePalette DarkPalette = new WidgetThemePalette(
            Color.FromArgb(255, 0x12, 0x17, 0x1D),
            Color.FromArgb(255, 0xEA, 0xF0, 0xF7),
            Color.FromArgb(255, 0x8B, 0x99, 0xAA),
            Color.FromArgb(255, 0x3D, 0xE0, 0x8A),
            Color.FromArgb(255, 0xFF, 0x6B, 0x6E));

        private static readonly WidgetThemePalette LightPalette = new WidgetThemePalette(
            Color.FromArgb(255, 0xF4, 0xF6, 0xF9),
            Color.FromArgb(255, 0x17, 0x21, 0x2B),
            Color.FromArgb(255, 0x5B, 0x68, 0x78),
            Color.FromArgb(255, 0x0B, 0x7A, 0x55),
            Color.FromArgb(255, 0xC9, 0x2A, 0x2A));

        private static readonly WidgetThemePalette TransparentPalette = new WidgetThemePalette(
            Color.FromArgb(191, 0x12, 0x17, 0x1D),
            Color.FromArgb(255, 0xEA, 0xF0, 0xF7),
            Color.FromArgb(255, 0x8B, 0x99, 0xAA),
            Color.FromArgb(255, 0x3D, 0xE0, 0x8A),
            Color.FromArgb(255, 0xFF, 0x6B, 0x6E));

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
            switch (theme)
            {
                case WidgetTheme.Light:
                    return LightPalette;
                case WidgetTheme.Transparent:
                    return TransparentPalette;
                case WidgetTheme.Dark:
                default:
                    return DarkPalette;
            }
        }
    }
}
