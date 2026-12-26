using System;
using System.Collections.Generic;
using System.Drawing;
using DeepSeekWorkTime.UI;

namespace DeepSeekWorkTime.Tests
{
    internal static class WindowPlacementTests
    {
        private static readonly Size WindowSize = new Size(340, 230);
        private static readonly Rectangle Primary = new Rectangle(0, 0, 1920, 1040);

        public static void Register(List<TestCase> tests)
        {
            tests.Add(new TestCase(
                "Без сохранённой позиции окно встаёт в правый нижний угол основной рабочей области",
                DefaultPositionIsBottomRightOfPrimaryArea));
            tests.Add(new TestCase(
                "Позиция по умолчанию учитывает масштаб основного экрана",
                DefaultPositionUsesPrimaryScale));
            tests.Add(new TestCase(
                "Сохранённая позиция на экране с большим DPI сохраняется без обрезки по масштабу этого экрана",
                SavedPositionOnHigherDpiScreenIsKept));
            tests.Add(new TestCase(
                "Сохранённая позиция на экране с меньшим DPI сохраняется без сдвига по масштабу основного экрана",
                SavedPositionOnLowerDpiScreenIsKept));
            tests.Add(new TestCase(
                "Позиция вне всех экранов прижимается с размером окна для масштаба ближайшего экрана",
                OffscreenPositionUsesNearestScreenScale));
            tests.Add(new TestCase(
                "Если ни один экран не вмещает окно в своём масштабе, используется позиция по умолчанию основного экрана",
                NoFittingScaledAreaFallsBackToDefault));
            tests.Add(new TestCase(
                "Позиция свёрнутого окна сохраняется по RestoreBounds, а не по координатам -32000",
                MinimizedWindowSavesRestoredPosition));
            tests.Add(new TestCase(
                "Сохранённая позиция в видимой области сохраняется",
                SavedVisiblePositionIsKept));
            tests.Add(new TestCase(
                "Позиция вне видимой области прижимается к ближайшей рабочей области",
                OffscreenPositionIsClamped));
            tests.Add(new TestCase(
                "Из нескольких мониторов выбирается ближайшая рабочая область",
                NearestWorkingAreaIsChosen));
            tests.Add(new TestCase(
                "Если ни один экран не вмещает окно, используется позиция по умолчанию",
                NoFittingAreaFallsBackToDefault));
        }

        private static void DefaultPositionIsBottomRightOfPrimaryArea()
        {
            Point position = WindowPlacement.Resolve(
                null,
                WindowSize,
                Primary,
                new Rectangle[] { Primary },
                16);

            TestAssert.Equal(new Point(1564, 794), position, "Позиция по умолчанию");

            Point noAreas = WindowPlacement.Resolve(
                null,
                WindowSize,
                Primary,
                new Rectangle[0],
                16);
            TestAssert.Equal(new Point(1564, 794), noAreas, "Позиция по умолчанию без списка экранов");
        }

        private static void SavedVisiblePositionIsKept()
        {
            Rectangle secondary = new Rectangle(1920, 0, 1920, 1040);
            Rectangle[] areas = new Rectangle[] { Primary, secondary };

            Point onPrimary = WindowPlacement.Resolve(
                new Point(100, 100),
                WindowSize,
                Primary,
                areas,
                16);
            TestAssert.Equal(new Point(100, 100), onPrimary, "Позиция на основном экране");

            Point onSecondary = WindowPlacement.Resolve(
                new Point(2000, 100),
                WindowSize,
                Primary,
                areas,
                16);
            TestAssert.Equal(new Point(2000, 100), onSecondary, "Позиция на втором экране");

            Rectangle leftMonitor = new Rectangle(-1920, 0, 1920, 1040);
            Point onLeftMonitor = WindowPlacement.Resolve(
                new Point(-1000, 100),
                WindowSize,
                Primary,
                new Rectangle[] { Primary, leftMonitor },
                16);
            TestAssert.Equal(new Point(-1000, 100), onLeftMonitor, "Позиция на экране с отрицательными координатами");
        }

        private static void OffscreenPositionIsClamped()
        {
            Rectangle[] areas = new Rectangle[] { Primary };

            Point offRightBottom = WindowPlacement.Resolve(
                new Point(3000, 1200),
                WindowSize,
                Primary,
                areas,
                16);
            TestAssert.Equal(new Point(1580, 810), offRightBottom, "Прижатие к правому нижнему краю");

            Point offLeft = WindowPlacement.Resolve(
                new Point(-500, 100),
                WindowSize,
                Primary,
                areas,
                16);
            TestAssert.Equal(new Point(0, 100), offLeft, "Прижатие к левому краю");

            Point partiallyOffRight = WindowPlacement.Resolve(
                new Point(1900, 100),
                WindowSize,
                Primary,
                areas,
                16);
            TestAssert.Equal(new Point(1580, 100), partiallyOffRight, "Частично видимая позиция прижимается");

            Rectangle leftMonitor = new Rectangle(-1920, 0, 1920, 1040);
            Point offLeftOfLeftMonitor = WindowPlacement.Resolve(
                new Point(-2500, 100),
                WindowSize,
                Primary,
                new Rectangle[] { Primary, leftMonitor },
                16);
            TestAssert.Equal(new Point(-1920, 100), offLeftOfLeftMonitor, "Прижатие к левому краю левого экрана");
        }

        private static void NearestWorkingAreaIsChosen()
        {
            Rectangle secondary = new Rectangle(1920, 0, 1920, 1040);
            Rectangle[] areas = new Rectangle[] { Primary, secondary };

            Point farRight = WindowPlacement.Resolve(
                new Point(4000, 100),
                WindowSize,
                Primary,
                areas,
                16);
            TestAssert.Equal(new Point(3500, 100), farRight, "Ближайший экран справа");

            Point leftOfPrimary = WindowPlacement.Resolve(
                new Point(-100, 200),
                WindowSize,
                Primary,
                areas,
                16);
            TestAssert.Equal(new Point(0, 200), leftOfPrimary, "Ближайший основной экран");

            Point spanningBoundary = WindowPlacement.Resolve(
                new Point(1800, 100),
                WindowSize,
                Primary,
                areas,
                16);
            TestAssert.Equal(new Point(1920, 100), spanningBoundary, "Окно на границе экранов прижимается к ближайшему");
        }

        private static void NoFittingAreaFallsBackToDefault()
        {
            Rectangle tiny = new Rectangle(0, 0, 200, 100);

            Point onTinyScreen = WindowPlacement.Resolve(
                new Point(500, 500),
                WindowSize,
                tiny,
                new Rectangle[] { tiny },
                16);
            TestAssert.Equal(new Point(0, 0), onTinyScreen, "Экран меньше окна даёт позицию по умолчанию");

            Point defaultOnTiny = WindowPlacement.Resolve(
                null,
                WindowSize,
                tiny,
                new Rectangle[] { tiny },
                16);
            TestAssert.Equal(new Point(0, 0), defaultOnTiny, "Позиция по умолчанию прижата к маленькому экрану");
        }

        private static void DefaultPositionUsesPrimaryScale()
        {
            Rectangle primary = new Rectangle(0, 0, 1920, 1040);
            ScreenWorkingArea[] screens = new ScreenWorkingArea[]
            {
                new ScreenWorkingArea(primary, 1.5f)
            };

            Point position = WindowPlacement.ResolveForScreens(
                null,
                primary,
                1.5f,
                screens,
                16,
                ScaledSize);

            TestAssert.Equal(new Point(1386, 671), position, "Позиция по умолчанию в масштабе 150%");
        }

        private static void SavedPositionOnHigherDpiScreenIsKept()
        {
            Rectangle primary = new Rectangle(0, 0, 1920, 1040);
            Rectangle secondary = new Rectangle(1920, 0, 2560, 1440);
            ScreenWorkingArea[] screens = new ScreenWorkingArea[]
            {
                new ScreenWorkingArea(primary, 1f),
                new ScreenWorkingArea(secondary, 1.5f)
            };

            Point position = WindowPlacement.ResolveForScreens(
                new Point(3970, 500),
                primary,
                1f,
                screens,
                16,
                ScaledSize);

            TestAssert.Equal(new Point(3970, 500), position, "Позиция у правого края экрана 150% сохраняется");
        }

        private static void SavedPositionOnLowerDpiScreenIsKept()
        {
            Rectangle primary = new Rectangle(0, 0, 2560, 1440);
            Rectangle secondary = new Rectangle(2560, 0, 1920, 1040);
            ScreenWorkingArea[] screens = new ScreenWorkingArea[]
            {
                new ScreenWorkingArea(primary, 1.5f),
                new ScreenWorkingArea(secondary, 1f)
            };

            Point position = WindowPlacement.ResolveForScreens(
                new Point(4140, 100),
                primary,
                1.5f,
                screens,
                16,
                ScaledSize);

            TestAssert.Equal(new Point(4140, 100), position, "Позиция у правого края экрана 100% не сдвигается размером основного экрана");
        }

        private static void OffscreenPositionUsesNearestScreenScale()
        {
            Rectangle primary = new Rectangle(0, 0, 1920, 1040);
            Rectangle secondary = new Rectangle(1920, 0, 2560, 1440);
            ScreenWorkingArea[] screens = new ScreenWorkingArea[]
            {
                new ScreenWorkingArea(primary, 1f),
                new ScreenWorkingArea(secondary, 1.5f)
            };

            Point position = WindowPlacement.ResolveForScreens(
                new Point(5000, 500),
                primary,
                1f,
                screens,
                16,
                ScaledSize);

            TestAssert.Equal(new Point(3970, 500), position, "Прижатие к экрану 150% учитывает его ширину окна 510");
        }

        private static void NoFittingScaledAreaFallsBackToDefault()
        {
            Rectangle tiny = new Rectangle(0, 0, 200, 100);
            ScreenWorkingArea[] screens = new ScreenWorkingArea[]
            {
                new ScreenWorkingArea(tiny, 1f),
                new ScreenWorkingArea(new Rectangle(200, 0, 200, 100), 1.5f)
            };

            Point position = WindowPlacement.ResolveForScreens(
                new Point(500, 500),
                tiny,
                1f,
                screens,
                16,
                ScaledSize);

            TestAssert.Equal(new Point(0, 0), position, "Ни один экран не вмещает окно — позиция по умолчанию");
        }

        private static void MinimizedWindowSavesRestoredPosition()
        {
            TestAssert.Equal(
                new Point(100, 200),
                WindowPlacement.PositionToSave(true, new Point(100, 200), new Rectangle(50, 60, 340, 230)),
                "Нормальное окно сохраняет текущую позицию");
            TestAssert.Equal(
                new Point(100, 200),
                WindowPlacement.PositionToSave(false, new Point(-32000, -32000), new Rectangle(100, 200, 340, 230)),
                "Свёрнутое окно сохраняет позицию из RestoreBounds");
        }

        private static Size ScaledSize(float scale)
        {
            return new Size(
                (int)Math.Round(340 * scale),
                (int)Math.Round(230 * scale));
        }
    }
}
