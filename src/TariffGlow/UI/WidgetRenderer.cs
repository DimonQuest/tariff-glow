using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using TariffGlow.WorkTime;

namespace TariffGlow.UI
{
    /// <summary>
    /// Состояние отрисовки: снимок времени, настройки и наведённый элемент.
    /// </summary>
    internal sealed class WidgetViewState
    {
        public WorkTimeState Time { get; private set; }
        public bool UseUtc { get; private set; }
        public WidgetTheme Theme { get; private set; }
        public bool AutostartEnabled { get; private set; }
        public WidgetControl Hovered { get; private set; }
        public string UpdateNoticeText { get; private set; }

        public WidgetViewState(
            WorkTimeState time,
            bool useUtc,
            WidgetTheme theme,
            bool autostartEnabled,
            WidgetControl hovered,
            string updateNoticeText)
        {
            Time = time;
            UseUtc = useUtc;
            Theme = theme;
            AutostartEnabled = autostartEnabled;
            Hovered = hovered;
            UpdateNoticeText = updateNoticeText;
        }
    }

    /// <summary>
    /// Ручная отрисовка карточки виджета в тёмной, светлой и прозрачной темах.
    /// Все темы используют один путь отрисовки; различается только палитра и
    /// альфа-канал фона (255 для тёмной и светлой, 191 для прозрачной).
    /// </summary>
    internal sealed class WidgetRenderer : IDisposable
    {
        private float _scale;
        private Font _badgeFont;
        private Font _clockFont;
        private Font _smallFont;
        private Font _countdownValueFont;
        private Font _themeIconFont;
        private Font _updateFont;

        public WidgetRenderer(float scale)
        {
            SetScale(scale);
        }

        public float Scale
        {
            get { return _scale; }
        }

        public void SetScale(float scale)
        {
            if (scale <= 0f)
            {
                throw new ArgumentOutOfRangeException("scale");
            }

            DisposeFonts();
            _scale = scale;
            _badgeFont = CreateFont("Segoe UI", 14.5f, FontStyle.Bold);
            _clockFont = CreateFont("Segoe UI", 62f, FontStyle.Bold);
            _smallFont = CreateFont("Segoe UI", 13.5f, FontStyle.Regular);
            _countdownValueFont = CreateFont("Segoe UI", 18f, FontStyle.Bold);
            _themeIconFont = CreateFont("Segoe UI Symbol", 16.5f, FontStyle.Regular);
            _updateFont = CreateFont("Segoe UI", 11.5f, FontStyle.Regular);
        }

        public void Paint(Graphics graphics, Size size, WidgetViewState view)
        {
            WorkTimeState state = view.Time;
            WidgetThemePalette palette = WidgetThemePalette.For(view.Theme);

            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            graphics.Clear(palette.Background);

            Color accent = state.IsCheapTime ? palette.CheapTimeColor : palette.ExpensiveTimeColor;

            DrawWindowGlow(graphics, size, accent);
            DrawBadge(graphics, state, accent);
            DrawClock(graphics, state, accent, palette);
            DrawZoneLabel(graphics, state, size, palette);
            DrawUtcCheckbox(graphics, view.UseUtc, view.Hovered == WidgetControl.Utc, palette);
            DrawAutostartCheckbox(
                graphics,
                view.AutostartEnabled,
                view.Hovered == WidgetControl.Autostart,
                palette);
            DrawCountdown(graphics, state, size, palette);
            if (!string.IsNullOrEmpty(view.UpdateNoticeText))
            {
                DrawUpdateNotice(
                    graphics,
                    view.UpdateNoticeText,
                    view.Hovered == WidgetControl.Update,
                    palette);
            }
            DrawThemeButton(graphics, view.Theme, view.Hovered == WidgetControl.Theme, palette);
            DrawCloseButton(graphics, view.Hovered == WidgetControl.Close, palette);
        }

        public void Dispose()
        {
            DisposeFonts();
        }

        private Font CreateFont(string family, float logicalPixels, FontStyle style)
        {
            return new Font(family, logicalPixels * _scale, style, GraphicsUnit.Pixel);
        }

        private void DisposeFonts()
        {
            DisposeFont(ref _badgeFont);
            DisposeFont(ref _clockFont);
            DisposeFont(ref _smallFont);
            DisposeFont(ref _countdownValueFont);
            DisposeFont(ref _themeIconFont);
            DisposeFont(ref _updateFont);
        }

        private static void DisposeFont(ref Font font)
        {
            if (font != null)
            {
                font.Dispose();
                font = null;
            }
        }

        private void DrawWindowGlow(Graphics graphics, Size size, Color accent)
        {
            float s = _scale;

            RectangleF topBand = new RectangleF(0f, 0f, size.Width, 46f * s);
            using (LinearGradientBrush brush = new LinearGradientBrush(
                topBand,
                WithAlpha(accent, 44),
                WithAlpha(accent, 0),
                90f))
            {
                graphics.FillRectangle(brush, topBand);
            }

            RectangleF bottomBand = new RectangleF(0f, size.Height - 38f * s, size.Width, 38f * s);
            using (LinearGradientBrush brush = new LinearGradientBrush(
                bottomBand,
                WithAlpha(accent, 0),
                WithAlpha(accent, 38),
                90f))
            {
                graphics.FillRectangle(brush, bottomBand);
            }

            RectangleF frame = new RectangleF(
                4f * s,
                4f * s,
                size.Width - 8f * s,
                size.Height - 8f * s);
            using (GraphicsPath path = CreateRoundedRectangle(frame, 18f * s))
            {
                DrawGlowPen(graphics, path, accent, 10f * s, 14);
                DrawGlowPen(graphics, path, accent, 6f * s, 24);
                DrawGlowPen(graphics, path, accent, 2.4f * s, 38);
                using (Pen border = new Pen(WithAlpha(accent, 105), Math.Max(1f, 1.2f * s)))
                {
                    border.LineJoin = LineJoin.Round;
                    graphics.DrawPath(border, path);
                }
            }
        }

        private void DrawBadge(Graphics graphics, WorkTimeState state, Color accent)
        {
            float s = _scale;
            float dotCenterX = 21f * s;
            float dotCenterY = 25f * s;

            DrawCircleGlow(graphics, dotCenterX, dotCenterY, 12f * s, accent, 18);
            DrawCircleGlow(graphics, dotCenterX, dotCenterY, 8f * s, accent, 32);
            DrawCircleGlow(graphics, dotCenterX, dotCenterY, 5.6f * s, accent, 55);

            using (SolidBrush dotBrush = new SolidBrush(accent))
            {
                float radius = 4.5f * s;
                graphics.FillEllipse(dotBrush, dotCenterX - radius, dotCenterY - radius, radius * 2f, radius * 2f);
            }

            RectangleF badgeRect = new RectangleF(32f * s, 8f * s, 226f * s, 34f * s);
            using (StringFormat format = CreateFormat(StringAlignment.Near))
            {
                DrawGlowText(graphics, state.PeriodLabel, _badgeFont, badgeRect, format, accent, accent, 1.8f * s);
            }
        }

        private void DrawClock(Graphics graphics, WorkTimeState state, Color accent, WidgetThemePalette palette)
        {
            float s = _scale;
            RectangleF clockRect = new RectangleF(4f * s, 42f * s, 332f * s, 88f * s);
            using (StringFormat format = CreateFormat(StringAlignment.Center))
            {
                DrawGlowText(graphics, state.ClockText, _clockFont, clockRect, format, palette.PrimaryText, accent, 3.1f * s);
            }
        }

        private void DrawZoneLabel(Graphics graphics, WorkTimeState state, Size size, WidgetThemePalette palette)
        {
            float s = _scale;
            RectangleF zoneRect = new RectangleF(0f, 127f * s, size.Width, 20f * s);
            using (StringFormat format = CreateFormat(StringAlignment.Center))
            using (SolidBrush brush = new SolidBrush(palette.MutedText))
            {
                graphics.DrawString(state.ZoneLabel, _smallFont, brush, zoneRect, format);
            }
        }

        private void DrawUtcCheckbox(Graphics graphics, bool useUtc, bool hover, WidgetThemePalette palette)
        {
            DrawCheckbox(
                graphics,
                "UTC",
                useUtc,
                hover,
                palette,
                WidgetLayout.UtcCheckbox(_scale));
        }

        private void DrawAutostartCheckbox(
            Graphics graphics,
            bool autostartEnabled,
            bool hover,
            WidgetThemePalette palette)
        {
            DrawCheckbox(
                graphics,
                "Автозапуск",
                autostartEnabled,
                hover,
                palette,
                WidgetLayout.AutostartCheckbox(_scale));
        }

        private void DrawCheckbox(
            Graphics graphics,
            string label,
            bool isChecked,
            bool hover,
            WidgetThemePalette palette,
            CheckboxLayout layout)
        {
            float s = _scale;
            Color opaqueBackground = palette.OpaqueBackground;
            RectangleF box = layout.Box;

            if (hover)
            {
                using (GraphicsPath path = CreateRoundedRectangle(layout.HitBounds, 7f * s))
                using (SolidBrush hoverBrush = new SolidBrush(Blend(opaqueBackground, palette.PrimaryText, 20)))
                {
                    graphics.FillPath(hoverBrush, path);
                }
            }

            using (GraphicsPath boxPath = CreateRoundedRectangle(box, 3.5f * s))
            {
                Color fillColor = isChecked
                    ? Blend(opaqueBackground, palette.PrimaryText, 36)
                    : opaqueBackground;
                using (SolidBrush fill = new SolidBrush(fillColor))
                {
                    graphics.FillPath(fill, boxPath);
                }

                Color borderColor = hover
                    ? palette.PrimaryText
                    : Blend(opaqueBackground, palette.PrimaryText, 190);
                using (Pen border = new Pen(borderColor, Math.Max(1f, 1.4f * s)))
                {
                    border.LineJoin = LineJoin.Round;
                    graphics.DrawPath(border, boxPath);
                }
            }

            if (isChecked)
            {
                using (Pen check = new Pen(palette.PrimaryText, Math.Max(1.5f, 2f * s)))
                {
                    check.StartCap = LineCap.Round;
                    check.EndCap = LineCap.Round;
                    check.LineJoin = LineJoin.Round;
                    graphics.DrawLines(
                        check,
                        new PointF[]
                        {
                            new PointF(box.Left + box.Width * 0.22f, box.Top + box.Height * 0.52f),
                            new PointF(box.Left + box.Width * 0.43f, box.Top + box.Height * 0.72f),
                            new PointF(box.Left + box.Width * 0.78f, box.Top + box.Height * 0.28f)
                        });
                }
            }

            using (StringFormat format = CreateFormat(StringAlignment.Near))
            using (SolidBrush brush = new SolidBrush(palette.PrimaryText))
            {
                graphics.DrawString(label, _smallFont, brush, layout.LabelBounds, format);
            }
        }

        private void DrawCountdown(Graphics graphics, WorkTimeState state, Size size, WidgetThemePalette palette)
        {
            float s = _scale;
            float top = 180f * s;
            float height = 28f * s;
            float gap = 5f * s;

            using (StringFormat measureFormat = new StringFormat(StringFormat.GenericTypographic))
            {
                measureFormat.FormatFlags |= StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces;
                SizeF labelSize = graphics.MeasureString(state.CountdownLabel, _smallFont, 1000, measureFormat);
                SizeF valueSize = graphics.MeasureString(state.CountdownText, _countdownValueFont, 1000, measureFormat);
                float totalWidth = labelSize.Width + gap + valueSize.Width;
                float startX = (size.Width - totalWidth) / 2f;

                using (StringFormat drawFormat = CreateFormat(StringAlignment.Near))
                using (SolidBrush labelBrush = new SolidBrush(palette.MutedText))
                using (SolidBrush valueBrush = new SolidBrush(palette.PrimaryText))
                {
                    RectangleF labelRect = new RectangleF(startX, top, labelSize.Width + 2f * s, height);
                    RectangleF valueRect = new RectangleF(startX + labelSize.Width + gap, top, valueSize.Width + 2f * s, height);
                    graphics.DrawString(state.CountdownLabel, _smallFont, labelBrush, labelRect, drawFormat);
                    graphics.DrawString(state.CountdownText, _countdownValueFont, valueBrush, valueRect, drawFormat);
                }
            }
        }

        private void DrawUpdateNotice(
            Graphics graphics,
            string text,
            bool hover,
            WidgetThemePalette palette)
        {
            float s = _scale;
            RectangleF bounds = WidgetLayout.UpdateNoticeBounds(s);
            Color fill = Blend(
                palette.OpaqueBackground,
                palette.PrimaryText,
                hover ? 32 : 16);
            Color border = Blend(
                palette.OpaqueBackground,
                palette.PrimaryText,
                hover ? 110 : 70);
            Color textColor = hover ? palette.PrimaryText : palette.MutedText;

            using (GraphicsPath path = CreateRoundedRectangle(bounds, bounds.Height / 2f))
            using (SolidBrush fillBrush = new SolidBrush(fill))
            using (Pen borderPen = new Pen(border, Math.Max(1f, 1f * s)))
            {
                graphics.FillPath(fillBrush, path);
                borderPen.LineJoin = LineJoin.Round;
                graphics.DrawPath(borderPen, path);
            }

            using (StringFormat format = CreateFormat(StringAlignment.Center))
            using (SolidBrush brush = new SolidBrush(textColor))
            {
                graphics.DrawString(text, _updateFont, brush, bounds, format);
            }
        }

        private void DrawThemeButton(Graphics graphics, WidgetTheme theme, bool themeHover, WidgetThemePalette palette)
        {
            float s = _scale;
            RectangleF bounds = WidgetLayout.ThemeButtonBounds(s);

            DrawButtonHover(graphics, bounds, themeHover, palette);

            string icon = WidgetThemeRules.NextIcon(theme);
            Color color = themeHover
                ? palette.PrimaryText
                : Blend(palette.OpaqueBackground, palette.MutedText, 220);

            using (StringFormat format = CreateFormat(StringAlignment.Center))
            using (SolidBrush brush = new SolidBrush(color))
            {
                graphics.DrawString(icon, _themeIconFont, brush, bounds, format);
            }
        }

        private void DrawCloseButton(Graphics graphics, bool closeHover, WidgetThemePalette palette)
        {
            float s = _scale;
            RectangleF bounds = WidgetLayout.CloseButtonBounds(s);

            DrawButtonHover(graphics, bounds, closeHover, palette);

            float centerX = bounds.X + bounds.Width / 2f;
            float centerY = bounds.Y + bounds.Height / 2f;
            float arm = 5f * s;
            Color color = closeHover
                ? palette.PrimaryText
                : Blend(palette.OpaqueBackground, palette.MutedText, 220);

            using (Pen pen = new Pen(color, Math.Max(1f, 1.8f * s)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                graphics.DrawLine(pen, centerX - arm, centerY - arm, centerX + arm, centerY + arm);
                graphics.DrawLine(pen, centerX + arm, centerY - arm, centerX - arm, centerY + arm);
            }
        }

        private void DrawButtonHover(
            Graphics graphics,
            RectangleF bounds,
            bool hover,
            WidgetThemePalette palette)
        {
            if (!hover)
            {
                return;
            }

            using (GraphicsPath path = CreateRoundedRectangle(bounds, 7f * _scale))
            using (SolidBrush hoverBrush = new SolidBrush(Blend(palette.OpaqueBackground, palette.PrimaryText, 22)))
            {
                graphics.FillPath(hoverBrush, path);
            }
        }

        private void DrawGlowText(
            Graphics graphics,
            string text,
            Font font,
            RectangleF layout,
            StringFormat format,
            Color fillColor,
            Color glowColor,
            float glowWidth)
        {
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddString(text, font.FontFamily, (int)font.Style, font.Size, layout, format);

                DrawGlowPen(graphics, path, glowColor, glowWidth * 2.2f, 16);
                DrawGlowPen(graphics, path, glowColor, glowWidth * 1.45f, 26);
                DrawGlowPen(graphics, path, glowColor, glowWidth * 0.8f, 48);

                using (SolidBrush brush = new SolidBrush(fillColor))
                {
                    graphics.FillPath(brush, path);
                }
            }
        }

        private static void DrawCircleGlow(Graphics graphics, float centerX, float centerY, float radius, Color color, int alpha)
        {
            using (SolidBrush brush = new SolidBrush(WithAlpha(color, alpha)))
            {
                graphics.FillEllipse(brush, centerX - radius, centerY - radius, radius * 2f, radius * 2f);
            }
        }

        private static void DrawGlowPen(Graphics graphics, GraphicsPath path, Color color, float width, int alpha)
        {
            using (Pen pen = new Pen(WithAlpha(color, alpha), width))
            {
                pen.LineJoin = LineJoin.Round;
                graphics.DrawPath(pen, path);
            }
        }

        private static StringFormat CreateFormat(StringAlignment alignment)
        {
            StringFormat format = new StringFormat();
            format.Alignment = alignment;
            format.LineAlignment = StringAlignment.Center;
            format.FormatFlags = StringFormatFlags.NoWrap;
            format.Trimming = StringTrimming.None;
            return format;
        }

        private static GraphicsPath CreateRoundedRectangle(RectangleF bounds, float radius)
        {
            float diameter = Math.Min(radius * 2f, Math.Min(bounds.Width, bounds.Height));
            GraphicsPath path = new GraphicsPath();

            if (diameter <= 0f)
            {
                path.AddRectangle(bounds);
                return path;
            }

            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180f, 90f);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270f, 90f);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0f, 90f);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        private static Color WithAlpha(Color color, int alpha)
        {
            return Color.FromArgb(alpha, color.R, color.G, color.B);
        }

        /// <summary>
        /// Смешивает цвет переднего плана с непрозрачным фоном и возвращает
        /// полностью непрозрачный цвет, чтобы элементы управления не просвечивали
        /// в прозрачной теме.
        /// </summary>
        private static Color Blend(Color background, Color foreground, int alpha)
        {
            int a = Math.Max(0, Math.Min(255, alpha));
            int inverse = 255 - a;
            int red = (background.R * inverse + foreground.R * a + 127) / 255;
            int green = (background.G * inverse + foreground.G * a + 127) / 255;
            int blue = (background.B * inverse + foreground.B * a + 127) / 255;
            return Color.FromArgb(255, red, green, blue);
        }
    }
}
