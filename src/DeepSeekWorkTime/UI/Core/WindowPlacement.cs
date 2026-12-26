using System;
using System.Collections.Generic;
using System.Drawing;

namespace DeepSeekWorkTime.UI
{
    /// <summary>
    /// Рабочая область экрана вместе с его масштабом DPI. Нужна, чтобы
    /// приводить позицию окна к видимой области с правильным размером окна.
    /// </summary>
    public sealed class ScreenWorkingArea
    {
        public Rectangle WorkingArea { get; private set; }
        public float Scale { get; private set; }

        public ScreenWorkingArea(Rectangle workingArea, float scale)
        {
            if (scale <= 0f)
            {
                throw new ArgumentOutOfRangeException("scale");
            }

            WorkingArea = workingArea;
            Scale = scale;
        }
    }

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

        /// <summary>
        /// Приводит сохранённую позицию к видимой области с учётом масштаба
        /// каждого экрана: окно на мониторе с другим DPI должно проверяться
        /// и прижиматься своим масштабированным размером.
        /// </summary>
        public static Point ResolveForScreens(
            Point? savedPosition,
            Rectangle primaryWorkingArea,
            float primaryScale,
            IList<ScreenWorkingArea> screens,
            int logicalMargin,
            Func<float, Size> sizeForScale)
        {
            if (primaryScale <= 0f)
            {
                throw new ArgumentOutOfRangeException("primaryScale");
            }

            if (logicalMargin < 0)
            {
                throw new ArgumentOutOfRangeException("logicalMargin");
            }

            if (sizeForScale == null)
            {
                throw new ArgumentNullException("sizeForScale");
            }

            Size primarySize = RequireSize(sizeForScale(primaryScale));
            int primaryMargin = (int)Math.Round(logicalMargin * primaryScale);
            Point defaultPosition = DefaultPosition(primarySize, primaryWorkingArea, primaryMargin);

            if (!savedPosition.HasValue || screens == null || screens.Count == 0)
            {
                return defaultPosition;
            }

            Point saved = savedPosition.Value;
            ScreenWorkingArea target = FindTarget(saved, screens);
            if (target == null)
            {
                return defaultPosition;
            }

            Size targetSize = RequireSize(sizeForScale(target.Scale));
            Rectangle targetWindow = new Rectangle(saved, targetSize);
            Point? nearest = null;
            long nearestDistance = long.MaxValue;

            foreach (ScreenWorkingArea screen in screens)
            {
                if (screen == null)
                {
                    continue;
                }

                if (ContainsFully(screen.WorkingArea, targetWindow))
                {
                    return saved;
                }

                Size screenSize = RequireSize(sizeForScale(screen.Scale));
                if (screen.WorkingArea.Width < screenSize.Width ||
                    screen.WorkingArea.Height < screenSize.Height)
                {
                    continue;
                }

                Point clamped = Clamp(saved, screenSize, screen.WorkingArea);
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

        /// <summary>
        /// Позиция для сохранения: у свёрнутого окна Location может быть
        /// служебной координатой -32000, поэтому берётся RestoreBounds.
        /// </summary>
        public static Point PositionToSave(
            bool isNormalWindow,
            Point currentLocation,
            Rectangle restoreBounds)
        {
            if (isNormalWindow)
            {
                return currentLocation;
            }

            if (restoreBounds.Width > 0 && restoreBounds.Height > 0)
            {
                return restoreBounds.Location;
            }

            return currentLocation;
        }

        private static ScreenWorkingArea FindTarget(Point saved, IList<ScreenWorkingArea> screens)
        {
            ScreenWorkingArea nearest = null;
            long nearestDistance = long.MaxValue;

            foreach (ScreenWorkingArea screen in screens)
            {
                if (screen == null)
                {
                    continue;
                }

                if (screen.WorkingArea.Contains(saved))
                {
                    return screen;
                }

                long distance = DistanceToArea(saved, screen.WorkingArea);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = screen;
                }
            }

            return nearest;
        }

        private static long DistanceToArea(Point point, Rectangle area)
        {
            long dx = 0;
            if (point.X < area.Left)
            {
                dx = area.Left - point.X;
            }
            else if (point.X >= area.Right)
            {
                dx = point.X - area.Right + 1;
            }

            long dy = 0;
            if (point.Y < area.Top)
            {
                dy = area.Top - point.Y;
            }
            else if (point.Y >= area.Bottom)
            {
                dy = point.Y - area.Bottom + 1;
            }

            return dx * dx + dy * dy;
        }

        private static Size RequireSize(Size size)
        {
            if (size.Width <= 0 || size.Height <= 0)
            {
                throw new ArgumentOutOfRangeException("sizeForScale");
            }

            return size;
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
