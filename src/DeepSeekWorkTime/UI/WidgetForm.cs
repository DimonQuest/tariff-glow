using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using DeepSeekWorkTime.Infrastructure;
using DeepSeekWorkTime.Settings;
using DeepSeekWorkTime.WorkTime;

namespace DeepSeekWorkTime.UI
{
    internal sealed class WidgetForm : Form
    {
        private readonly Timer _timer;
        private readonly HolidayLoader _holidayLoader;
        private readonly System.Threading.Timer _holidayTimer;
        private readonly SettingsStore _settingsStore;
        private readonly WidgetSettings _settings;
        private readonly AutostartService _autostart;
        private readonly ToolTip _toolTip;
        private HolidayCalendar _holidays;
        private WidgetRenderer _renderer;
        private WorkTimeState _state;
        private Bitmap _paintSurface;
        private bool _autostartEnabled;
        private bool _closeHover;
        private bool _themeHover;
        private bool _utcHover;
        private bool _autostartHover;
        private int _holidayRefreshRunning;

        public WidgetForm()
            : this(new AppPaths())
        {
        }

        internal WidgetForm(AppPaths paths)
        {
            if (paths == null)
            {
                throw new ArgumentNullException("paths");
            }

            _settingsStore = new SettingsStore(paths);
            _settings = _settingsStore.Load();
            _autostart = new AutostartService(
                new WindowsRunRegistry(),
                Application.ExecutablePath,
                AppLog.Write);
            _holidayLoader = new HolidayLoader(
                paths.DataDirectory,
                delegate { return DateTimeOffset.UtcNow; },
                HolidayHttp.Get,
                AppLog.Write);
            _holidays = _holidayLoader.LoadLocal();
            _holidayTimer = new System.Threading.Timer(
                OnHolidayTimerTick,
                null,
                System.Threading.Timeout.Infinite,
                System.Threading.Timeout.Infinite);
            _renderer = new WidgetRenderer(1f);
            _toolTip = new ToolTip();
            _toolTip.ShowAlways = true;
            _toolTip.InitialDelay = 300;
            _toolTip.ReshowDelay = 100;
            _timer = new Timer();
            _timer.Tick += OnTimerTick;

            Text = "DeepSeek WorkTime";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = true;
            TopMost = false;
            WindowState = FormWindowState.Normal;
            MaximizeBox = false;
            MinimizeBox = true;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                // Окно рисуется через UpdateLayeredWindow: попиксельная
                // прозрачность позволяет фону быть на 75% непрозрачным,
                // а тексту, часам, бейджу и элементам управления — на 100%.
                parameters.ExStyle |= NativeMethods.WsExLayered;
                return parameters;
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            ApplyScale(GetWindowDpi(Handle) / 96f);
            ApplyInitialPosition();
            _autostartEnabled = _autostart.SynchronizeOnStartup();
            UpdateState();
            ScheduleNextTick();
            _timer.Start();
            _holidayTimer.Change(TimeSpan.Zero, TimeSpan.FromDays(1));
            PaintLayeredWindow();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            PaintLayeredWindow();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Фон полностью закрашивается в OnPaint, чтобы не было мерцания.
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            if (_state == null)
            {
                UpdateState();
            }

            PaintLayeredWindow();
        }

        private void PaintLayeredWindow()
        {
            Size size = ClientSize;
            if (size.Width <= 0 || size.Height <= 0)
            {
                return;
            }

            if (_paintSurface == null || _paintSurface.Size != size)
            {
                if (_paintSurface != null)
                {
                    _paintSurface.Dispose();
                }

                _paintSurface = new Bitmap(
                    size.Width,
                    size.Height,
                    PixelFormat.Format32bppPArgb);
            }

            using (Graphics graphics = Graphics.FromImage(_paintSurface))
            {
                _renderer.Paint(
                    graphics,
                    size,
                    _state,
                    _settings.UseUtc,
                    _settings.Theme,
                    _closeHover,
                    _themeHover,
                    _utcHover,
                    _autostartEnabled,
                    _autostartHover);
            }

            IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
            IntPtr memoryDc = NativeMethods.CreateCompatibleDC(screenDc);
            IntPtr dibHandle = IntPtr.Zero;
            IntPtr previousBitmap = IntPtr.Zero;
            try
            {
                // GDI+ Bitmap.GetHbitmap не сохраняет альфа-канал, поэтому копируем
                // предумноженные ARGB-пиксели в 32-битную DIB-секцию сами.
                NativeMethods.BitmapInfoHeader header = new NativeMethods.BitmapInfoHeader();
                header.Size = Marshal.SizeOf(typeof(NativeMethods.BitmapInfoHeader));
                header.Width = size.Width;
                header.Height = -size.Height;
                header.Planes = 1;
                header.BitCount = 32;
                header.Compression = 0;
                header.SizeImage = size.Width * size.Height * 4;

                IntPtr bits;
                dibHandle = NativeMethods.CreateDIBSection(
                    memoryDc,
                    ref header,
                    0,
                    out bits,
                    IntPtr.Zero,
                    0);
                if (dibHandle == IntPtr.Zero)
                {
                    return;
                }

                BitmapData data = _paintSurface.LockBits(
                    new Rectangle(0, 0, size.Width, size.Height),
                    ImageLockMode.ReadOnly,
                    PixelFormat.Format32bppPArgb);
                try
                {
                    int rowBytes = size.Width * 4;
                    for (int y = 0; y < size.Height; y++)
                    {
                        NativeMethods.CopyMemory(
                            IntPtr.Add(bits, y * rowBytes),
                            IntPtr.Add(data.Scan0, y * data.Stride),
                            new UIntPtr((uint)rowBytes));
                    }
                }
                finally
                {
                    _paintSurface.UnlockBits(data);
                }

                previousBitmap = NativeMethods.SelectObject(memoryDc, dibHandle);

                NativeMethods.Size layeredSize = new NativeMethods.Size();
                layeredSize.Width = size.Width;
                layeredSize.Height = size.Height;

                NativeMethods.Point destination = new NativeMethods.Point();
                destination.X = Left;
                destination.Y = Top;
                NativeMethods.Point source = new NativeMethods.Point();

                NativeMethods.BlendFunction blend = new NativeMethods.BlendFunction();
                blend.BlendOp = NativeMethods.AcSrcOver;
                blend.BlendFlags = 0;
                blend.SourceConstantAlpha = 255;
                blend.AlphaFormat = NativeMethods.AcSrcAlpha;

                NativeMethods.UpdateLayeredWindow(
                    Handle,
                    screenDc,
                    ref destination,
                    ref layeredSize,
                    memoryDc,
                    ref source,
                    0,
                    ref blend,
                    NativeMethods.UlwAlpha);
            }
            finally
            {
                if (previousBitmap != IntPtr.Zero)
                {
                    NativeMethods.SelectObject(memoryDc, previousBitmap);
                }

                if (dibHandle != IntPtr.Zero)
                {
                    NativeMethods.DeleteObject(dibHandle);
                }

                if (memoryDc != IntPtr.Zero)
                {
                    NativeMethods.DeleteDC(memoryDc);
                }

                if (screenDc != IntPtr.Zero)
                {
                    NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            UpdateHover(e.X, e.Y);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            UpdateHover(-1, -1);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button == MouseButtons.Left &&
                !WidgetLayout.IsOverControl(_renderer.Scale, e.X, e.Y))
            {
                NativeMethods.ReleaseCapture();
                NativeMethods.SendMessage(
                    Handle,
                    NativeMethods.WmNcLButtonDown,
                    new IntPtr(NativeMethods.HtCaption),
                    IntPtr.Zero);
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            HandleClick(e);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            // Быстрые повторные нажатия на кнопки должны обрабатываться как
            // отдельные клики, а не теряться во втором клике двойного щелчка.
            HandleClick(e);
        }

        private void HandleClick(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            if (IsOverCloseButton(e.X, e.Y))
            {
                Close();
            }
            else if (IsOverThemeButton(e.X, e.Y))
            {
                ToggleTheme();
            }
            else if (IsOverUtcCheckbox(e.X, e.Y))
            {
                ToggleUtc();
            }
            else if (IsOverAutostartCheckbox(e.X, e.Y))
            {
                ToggleAutostart();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            SaveSettings();
            base.OnFormClosing(e);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);

            if (m.Msg == NativeMethods.WmExitSizeMove)
            {
                SaveSettings();
            }

            if (m.Msg == NativeMethods.WmDpiChanged && m.LParam != IntPtr.Zero)
            {
                int newDpi = (int)(m.WParam.ToInt64() & 0xFFFF);
                if (newDpi > 0)
                {
                    NativeMethods.Rect suggested = (NativeMethods.Rect)Marshal.PtrToStructure(
                        m.LParam,
                        typeof(NativeMethods.Rect));
                    float scale = newDpi / 96f;
                    Size scaledSize = ApplyScale(scale);
                    Bounds = new Rectangle(suggested.Left, suggested.Top, scaledSize.Width, scaledSize.Height);
                    PaintLayeredWindow();
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_timer != null)
                {
                    _timer.Stop();
                    _timer.Tick -= OnTimerTick;
                    _timer.Dispose();
                }

                if (_holidayTimer != null)
                {
                    _holidayTimer.Dispose();
                }

                if (_renderer != null)
                {
                    _renderer.Dispose();
                    _renderer = null;
                }

                if (_paintSurface != null)
                {
                    _paintSurface.Dispose();
                    _paintSurface = null;
                }

                if (_toolTip != null)
                {
                    _toolTip.Dispose();
                }
            }

            base.Dispose(disposing);
        }

        private void OnTimerTick(object sender, EventArgs e)
        {
            UpdateState();
            ScheduleNextTick();
            PaintLayeredWindow();
        }

        private void OnHolidayTimerTick(object state)
        {
            if (System.Threading.Interlocked.CompareExchange(ref _holidayRefreshRunning, 1, 0) != 0)
            {
                return;
            }

            try
            {
                HolidayCalendar updated = _holidayLoader.Refresh();
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        if (IsDisposed)
                        {
                            return;
                        }

                        _holidays = updated;
                        UpdateState();
                        PaintLayeredWindow();
                    }));
                }
                catch (InvalidOperationException)
                {
                }
            }
            catch (Exception exception)
            {
                AppLog.Error("Не удалось обновить Государственные праздники Китая", exception);
            }
            finally
            {
                System.Threading.Interlocked.Exchange(ref _holidayRefreshRunning, 0);
            }
        }

        private void UpdateState()
        {
            _state = WorkTimeEngine.Calculate(
                DateTimeOffset.UtcNow,
                _holidays,
                TimeZoneInfo.Local,
                _settings.UseUtc ? ClockDisplayMode.Utc : ClockDisplayMode.Local);
        }

        private void ScheduleNextTick()
        {
            int millisecondsUntilNextSecond = 1000 - DateTime.UtcNow.Millisecond;
            _timer.Interval = Math.Max(20, millisecondsUntilNextSecond + 15);
        }

        private void ApplyInitialPosition()
        {
            Rectangle primaryArea = Screen.PrimaryScreen.WorkingArea;
            List<Rectangle> workingAreas = new List<Rectangle>();
            foreach (Screen screen in Screen.AllScreens)
            {
                workingAreas.Add(screen.WorkingArea);
            }

            int margin = (int)Math.Round(WidgetLayout.EdgeMargin * _renderer.Scale);
            Location = WindowPlacement.Resolve(
                _settings.GetSavedPosition(),
                Size,
                primaryArea,
                workingAreas,
                margin);
        }

        private Size ApplyScale(float scale)
        {
            _renderer.SetScale(scale);
            Size size = WidgetLayout.ScaledSize(scale);
            Size = size;
            return size;
        }

        private bool IsOverCloseButton(int x, int y)
        {
            return WidgetLayout.IsOverCloseButton(_renderer.Scale, x, y);
        }

        private bool IsOverThemeButton(int x, int y)
        {
            return WidgetLayout.IsOverThemeButton(_renderer.Scale, x, y);
        }

        private bool IsOverUtcCheckbox(int x, int y)
        {
            return WidgetLayout.IsOverUtcCheckbox(_renderer.Scale, x, y);
        }

        private bool IsOverAutostartCheckbox(int x, int y)
        {
            return WidgetLayout.IsOverAutostartCheckbox(_renderer.Scale, x, y);
        }

        private static float GetWindowDpi(IntPtr windowHandle)
        {
            try
            {
                uint dpi = NativeMethods.GetDpiForWindow(windowHandle);
                if (dpi >= 48)
                {
                    return dpi;
                }
            }
            catch (EntryPointNotFoundException)
            {
            }
            catch (DllNotFoundException)
            {
            }

            using (Graphics graphics = Graphics.FromHwnd(windowHandle))
            {
                return Math.Max(96f, (float)Math.Round(graphics.DpiX));
            }
        }

        private void ToggleUtc()
        {
            _settings.UseUtc = !_settings.UseUtc;
            UpdateState();
            SaveSettings();
            PaintLayeredWindow();
        }

        private void ToggleAutostart()
        {
            bool desired = !_autostartEnabled;
            bool actual = _autostart.SetEnabled(desired);
            if (actual != desired)
            {
                AppLog.Write(
                    desired
                        ? "Автозапуск не включён: состояние чекбокса возвращено в выключенное."
                        : "Автозапуск не выключен: состояние чекбокса возвращено во включённое.");
            }

            _autostartEnabled = actual;
            PaintLayeredWindow();
        }

        private void ToggleTheme()
        {
            _settings.Theme = WidgetThemeRules.Next(_settings.Theme);
            SaveSettings();
            PaintLayeredWindow();

            if (_themeHover)
            {
                _toolTip.Hide(this);
                ShowThemeTooltip();
            }
        }

        private void ShowThemeTooltip()
        {
            RectangleF bounds = WidgetLayout.ThemeButtonBounds(_renderer.Scale);
            _toolTip.Show(
                WidgetThemeRules.NextTooltip(_settings.Theme),
                this,
                (int)Math.Round(bounds.Left),
                (int)Math.Round(bounds.Bottom + 4f * _renderer.Scale),
                5000);
        }

        private void SaveSettings()
        {
            _settings.SetSavedPosition(Location);
            _settingsStore.TrySave(_settings);
        }

        private void UpdateHover(int x, int y)
        {
            bool closeHover = IsOverCloseButton(x, y);
            bool themeHover = IsOverThemeButton(x, y);
            bool utcHover = IsOverUtcCheckbox(x, y);
            bool autostartHover = IsOverAutostartCheckbox(x, y);
            bool themeHoverChanged = _themeHover != themeHover;
            bool changed =
                _closeHover != closeHover ||
                _themeHover != themeHover ||
                _utcHover != utcHover ||
                _autostartHover != autostartHover;

            _closeHover = closeHover;
            _themeHover = themeHover;
            _utcHover = utcHover;
            _autostartHover = autostartHover;
            Cursor = (closeHover || themeHover || utcHover || autostartHover) ? Cursors.Hand : Cursors.Default;

            if (themeHoverChanged)
            {
                if (themeHover)
                {
                    ShowThemeTooltip();
                }
                else
                {
                    _toolTip.Hide(this);
                }
            }

            if (changed)
            {
                PaintLayeredWindow();
            }
        }
    }
}
