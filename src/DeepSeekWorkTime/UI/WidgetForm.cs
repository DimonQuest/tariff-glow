using System;
using System.Collections.Generic;
using System.Drawing;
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
        private HolidayCalendar _holidays;
        private WidgetRenderer _renderer;
        private WorkTimeState _state;
        private bool _closeHover;
        private bool _utcHover;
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
            _timer = new Timer();
            _timer.Tick += OnTimerTick;

            Text = "DeepSeek WorkTime";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = true;
            TopMost = false;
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

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            ApplyScale(GetWindowDpi(Handle) / 96f);
            ApplyInitialPosition();
            UpdateState();
            ScheduleNextTick();
            _timer.Start();
            _holidayTimer.Change(TimeSpan.Zero, TimeSpan.FromDays(1));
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

            _renderer.Paint(e.Graphics, ClientSize, _state, _settings.UseUtc, _closeHover, _utcHover);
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
                !IsOverCloseButton(e.X, e.Y) &&
                !IsOverUtcCheckbox(e.X, e.Y))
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

            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            if (IsOverCloseButton(e.X, e.Y))
            {
                Close();
            }
            else if (IsOverUtcCheckbox(e.X, e.Y))
            {
                ToggleUtc();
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
                    Invalidate();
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
            }

            base.Dispose(disposing);
        }

        private void OnTimerTick(object sender, EventArgs e)
        {
            UpdateState();
            ScheduleNextTick();
            Invalidate();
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
                        Invalidate();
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

        private bool IsOverUtcCheckbox(int x, int y)
        {
            return WidgetLayout.IsOverUtcCheckbox(_renderer.Scale, x, y);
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
            Invalidate();
        }

        private void SaveSettings()
        {
            _settings.SetSavedPosition(Location);
            _settingsStore.TrySave(_settings);
        }

        private void UpdateHover(int x, int y)
        {
            bool closeHover = IsOverCloseButton(x, y);
            bool utcHover = IsOverUtcCheckbox(x, y);
            bool changed = _closeHover != closeHover || _utcHover != utcHover;

            _closeHover = closeHover;
            _utcHover = utcHover;
            Cursor = (closeHover || utcHover) ? Cursors.Hand : Cursors.Default;

            if (changed)
            {
                Invalidate();
            }
        }
    }
}
