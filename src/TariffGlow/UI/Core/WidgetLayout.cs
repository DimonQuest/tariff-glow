using System;
using System.Drawing;

namespace TariffGlow.UI
{
    /// <summary>
    /// Интерактивные элементы виджета. Единый список используется для
    /// хит-тестинга, наведения, кликов и запрета перетаскивания окна.
    /// </summary>
    internal enum WidgetControl
    {
        None,
        Close,
        Theme,
        Utc,
        Autostart,
        Update
    }

    /// <summary>
    /// Геометрия чекбокса: квадратик, подпись и общая хит-область.
    /// </summary>
    internal sealed class CheckboxLayout
    {
        public RectangleF Box { get; private set; }
        public RectangleF LabelBounds { get; private set; }
        public RectangleF HitBounds { get; private set; }

        public CheckboxLayout(RectangleF box, RectangleF labelBounds, RectangleF hitBounds)
        {
            Box = box;
            LabelBounds = labelBounds;
            HitBounds = hitBounds;
        }

        public bool Contains(int x, int y)
        {
            return HitBounds.Contains(x, y);
        }
    }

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

        private const float UpdateNoticeLeft = 70f;
        private const float UpdateNoticeTop = 208f;
        private const float UpdateNoticeWidth = 200f;
        private const float UpdateNoticeHeight = 18f;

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

        public static RectangleF CloseButtonBounds(float scale)
        {
            return new RectangleF(
                CloseButtonLeft * scale,
                CloseButtonTop * scale,
                CloseButtonSize * scale,
                CloseButtonSize * scale);
        }

        public static CheckboxLayout UtcCheckbox(float scale)
        {
            return CreateCheckbox(scale, UtcCheckboxLeft, UtcLabelWidth);
        }

        public static CheckboxLayout AutostartCheckbox(float scale)
        {
            return CreateCheckbox(scale, AutostartCheckboxLeft, AutostartLabelWidth);
        }

        /// <summary>
        /// Полоса уведомления об обновлении в нижней части окна. Она
        /// показывается только при наличии новой версии.
        /// </summary>
        public static RectangleF UpdateNoticeBounds(float scale)
        {
            return new RectangleF(
                UpdateNoticeLeft * scale,
                UpdateNoticeTop * scale,
                UpdateNoticeWidth * scale,
                UpdateNoticeHeight * scale);
        }

        /// <summary>
        /// Единый хит-тест всех интерактивных областей окна.
        /// </summary>
        public static WidgetControl HitTest(
            float scale,
            int x,
            int y,
            bool updateVisible = false)
        {
            if (CloseButtonBounds(scale).Contains(x, y))
            {
                return WidgetControl.Close;
            }

            if (ThemeButtonBounds(scale).Contains(x, y))
            {
                return WidgetControl.Theme;
            }

            if (UtcCheckbox(scale).Contains(x, y))
            {
                return WidgetControl.Utc;
            }

            if (AutostartCheckbox(scale).Contains(x, y))
            {
                return WidgetControl.Autostart;
            }

            if (updateVisible && UpdateNoticeBounds(scale).Contains(x, y))
            {
                return WidgetControl.Update;
            }

            return WidgetControl.None;
        }

        /// <summary>
        /// Элементы управления, клик по которым не должен начинать
        /// перетаскивание окна за фон.
        /// </summary>
        public static bool IsOverControl(
            float scale,
            int x,
            int y,
            bool updateVisible = false)
        {
            return HitTest(scale, x, y, updateVisible) != WidgetControl.None;
        }

        private static CheckboxLayout CreateCheckbox(float scale, float left, float labelWidth)
        {
            RectangleF box = new RectangleF(
                left * scale,
                CheckboxTop * scale,
                CheckboxSize * scale,
                CheckboxSize * scale);
            RectangleF label = new RectangleF(
                (left + CheckboxSize + CheckboxLabelGap) * scale,
                (CheckboxTop + CheckboxLabelOffsetY) * scale,
                labelWidth * scale,
                (CheckboxSize + 8f) * scale);
            RectangleF hit = new RectangleF(
                (left - CheckboxHitPaddingX) * scale,
                (CheckboxTop - CheckboxHitPaddingY) * scale,
                (CheckboxSize + CheckboxLabelGap + labelWidth + CheckboxHitPaddingX * 2f) * scale,
                (CheckboxSize + CheckboxHitPaddingY * 2f) * scale);
            return new CheckboxLayout(box, label, hit);
        }
    }
}
