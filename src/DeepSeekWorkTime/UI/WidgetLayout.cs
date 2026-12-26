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

        private const float CheckboxTop = 152f;
        private const float CheckboxSize = 16f;
        private const float CheckboxLabelGap = 8f;
        private const float CheckboxLabelOffsetY = -4f;
        private const float CheckboxHitPaddingX = 8f;
        private const float CheckboxHitPaddingY = 6f;

        private const float UtcCheckboxLeft = 72f;
        private const float UtcLabelWidth = 36f;

        private const float AutostartCheckboxLeft = 150f;
        private const float AutostartLabelWidth = 100f;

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
            return CheckboxBox(scale, UtcCheckboxLeft);
        }

        public static RectangleF UtcLabelBounds(float scale)
        {
            return CheckboxLabelBounds(scale, UtcCheckboxLeft, UtcLabelWidth);
        }

        public static RectangleF UtcCheckboxHitBounds(float scale)
        {
            return CheckboxHitBounds(scale, UtcCheckboxLeft, UtcLabelWidth);
        }

        public static bool IsOverUtcCheckbox(float scale, int x, int y)
        {
            return UtcCheckboxHitBounds(scale).Contains(x, y);
        }

        public static RectangleF AutostartCheckboxBox(float scale)
        {
            return CheckboxBox(scale, AutostartCheckboxLeft);
        }

        public static RectangleF AutostartLabelBounds(float scale)
        {
            return CheckboxLabelBounds(scale, AutostartCheckboxLeft, AutostartLabelWidth);
        }

        public static RectangleF AutostartCheckboxHitBounds(float scale)
        {
            return CheckboxHitBounds(scale, AutostartCheckboxLeft, AutostartLabelWidth);
        }

        public static bool IsOverAutostartCheckbox(float scale, int x, int y)
        {
            return AutostartCheckboxHitBounds(scale).Contains(x, y);
        }

        /// <summary>
        /// Элементы управления, клик по которым не должен начинать
        /// перетаскивание окна за фон.
        /// </summary>
        public static bool IsOverControl(float scale, int x, int y)
        {
            return IsOverCloseButton(scale, x, y) ||
                IsOverThemeButton(scale, x, y) ||
                IsOverUtcCheckbox(scale, x, y) ||
                IsOverAutostartCheckbox(scale, x, y);
        }

        private static RectangleF CheckboxBox(float scale, float left)
        {
            return new RectangleF(
                left * scale,
                CheckboxTop * scale,
                CheckboxSize * scale,
                CheckboxSize * scale);
        }

        private static RectangleF CheckboxLabelBounds(float scale, float left, float labelWidth)
        {
            return new RectangleF(
                (left + CheckboxSize + CheckboxLabelGap) * scale,
                (CheckboxTop + CheckboxLabelOffsetY) * scale,
                labelWidth * scale,
                (CheckboxSize + 8f) * scale);
        }

        private static RectangleF CheckboxHitBounds(float scale, float left, float labelWidth)
        {
            return new RectangleF(
                (left - CheckboxHitPaddingX) * scale,
                (CheckboxTop - CheckboxHitPaddingY) * scale,
                (CheckboxSize + CheckboxLabelGap + labelWidth + CheckboxHitPaddingX * 2f) * scale,
                (CheckboxSize + CheckboxHitPaddingY * 2f) * scale);
        }
    }
}
