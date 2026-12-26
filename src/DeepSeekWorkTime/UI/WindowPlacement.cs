using System;
using System.Collections.Generic;
using System.Drawing;

namespace DeepSeekWorkTime.UI
{
    /// <summary>
    /// Чистая геометрия начальной позиции окна: позиция по умолчанию и
    /// приведение сохранённой позиции к видимой области хотя бы одного экрана.
    /// </summary>
    public static class WindowPlacement
    {
        public static Point Resolve(
            Point? savedPosition,
            Size windowSize,
            Rectangle primaryWorkingArea,
            IList<Rectangle> workingAreas,
            int margin)
        {
            if (windowSize.Width <= 0 || windowSize.Height <= 0)
            {
                throw new ArgumentOutOfRangeException("windowSize");
            }

            if (margin < 0)
            {
                throw new ArgumentOutOfRangeException("margin");
            }

            Point defaultPosition = DefaultPosition(windowSize, primaryWorkingArea, margin);
            if (!savedPosition.HasValue)
            {
                return defaultPosition;
            }

            Point saved = savedPosition.Value;
            if (workingAreas == null)
            {
                return defaultPosition;
            }

            Rectangle window = new Rectangle(saved, windowSize);
            Point? nearest = null;
            long nearestDistance = long.MaxValue;

            foreach (Rectangle area in workingAreas)
            {
                if (ContainsFully(area, window))
                {
                    return saved;
                }

                if (area.Width < windowSize.Width || area.Height < windowSize.Height)
                {
                    continue;
                }

                Point clamped = Clamp(saved, windowSize, area);
                long dx = (long)clamped.X - saved.X;
                long dy = (long)clamped.Y - saved.Y;
                long distance = dx * dx + dy * dy;
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = clamped;
                }
            }

            return nearest.HasValue ? nearest.Value : defaultPosition;
        }

        private static Point DefaultPosition(Size windowSize, Rectangle primaryWorkingArea, int margin)
        {
            int x = primaryWorkingArea.Right - windowSize.Width - margin;
            int y = primaryWorkingArea.Bottom - windowSize.Height - margin;
            x = Math.Max(primaryWorkingArea.Left, x);
            y = Math.Max(primaryWorkingArea.Top, y);
            return new Point(x, y);
        }

        private static bool ContainsFully(Rectangle area, Rectangle window)
        {
            return window.Left >= area.Left &&
                window.Top >= area.Top &&
                window.Right <= area.Right &&
                window.Bottom <= area.Bottom;
        }

        private static Point Clamp(Point position, Size windowSize, Rectangle area)
        {
            int maxX = Math.Max(area.Left, area.Right - windowSize.Width);
            int maxY = Math.Max(area.Top, area.Bottom - windowSize.Height);
            int x = Math.Min(Math.Max(position.X, area.Left), maxX);
            int y = Math.Min(Math.Max(position.Y, area.Top), maxY);
            return new Point(x, y);
        }
    }
}
