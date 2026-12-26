using System;
using System.Drawing;

namespace DeepSeekWorkTime.UI
{
    /// <summary>
    /// Общие размеры и геометрия окна, которые нужны и форме, и отрисовке.
    /// </summary>
    internal static class WidgetLayout
    {
        public const int LogicalWidth = 340;
        public const int LogicalHeight = 230;
        public const int EdgeMargin = 16;

        private const float ThemeButtonLeft = 258f;
        private const float ThemeButtonTop = 10f;
        private const float ThemeButtonSize = 30f;

        private const float CloseButtonLeft = 296f;
        private const float CloseButtonTop = 10f;
        private const float CloseButtonSize = 30f;

        private const float UtcCheckboxLeft = 144f;
        private const float UtcCheckboxTop = 152f;
        private const float UtcCheckboxSize = 16f;
        private const float UtcLabelGap = 8f;
        private const float UtcLabelWidth = 36f;
        private const float UtcHitPaddingX = 8f;
        private const float UtcHitPaddingY = 6f;

        public static Size ScaledSize(float scale)
        {
            return new Size(
                (int)Math.Round(LogicalWidth * scale),
                (int)Math.Round(LogicalHeight * scale));
        }

        public static RectangleF ThemeButtonBounds(float scale)
        {
            return new RectangleF(
                ThemeButtonLeft * scale,
                ThemeButtonTop * scale,
                ThemeButtonSize * scale,
                ThemeButtonSize * scale);
        }

        public static bool IsOverThemeButton(float scale, int x, int y)
        {
            return ThemeButtonBounds(scale).Contains(x, y);
        }

        public static RectangleF CloseButtonBounds(float scale)
        {
            return new RectangleF(
                CloseButtonLeft * scale,
                CloseButtonTop * scale,
                CloseButtonSize * scale,
                CloseButtonSize * scale);
        }

        public static bool IsOverCloseButton(float scale, int x, int y)
        {
            return CloseButtonBounds(scale).Contains(x, y);
        }

        public static RectangleF UtcCheckboxBox(float scale)
        {
            return new RectangleF(
                UtcCheckboxLeft * scale,
                UtcCheckboxTop * scale,
                UtcCheckboxSize * scale,
                UtcCheckboxSize * scale);
        }

        public static RectangleF UtcLabelBounds(float scale)
        {
            return new RectangleF(
                (UtcCheckboxLeft + UtcCheckboxSize + UtcLabelGap) * scale,
                (UtcCheckboxTop - 4f) * scale,
                UtcLabelWidth * scale,
                (UtcCheckboxSize + 8f) * scale);
        }

        public static RectangleF UtcCheckboxHitBounds(float scale)
        {
            return new RectangleF(
                (UtcCheckboxLeft - UtcHitPaddingX) * scale,
                (UtcCheckboxTop - UtcHitPaddingY) * scale,
                (UtcCheckboxSize + UtcLabelGap + UtcLabelWidth + UtcHitPaddingX * 2f) * scale,
                (UtcCheckboxSize + UtcHitPaddingY * 2f) * scale);
        }

        public static bool IsOverUtcCheckbox(float scale, int x, int y)
        {
            return UtcCheckboxHitBounds(scale).Contains(x, y);
        }
    }
}
