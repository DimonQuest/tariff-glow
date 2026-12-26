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

        private const float CloseButtonLeft = 296f;
        private const float CloseButtonTop = 10f;
        private const float CloseButtonSize = 30f;

        public static Size ScaledSize(float scale)
        {
            return new Size(
                (int)Math.Round(LogicalWidth * scale),
                (int)Math.Round(LogicalHeight * scale));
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
    }
}
