using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using DeepSeekWorkTime.WorkTime;

namespace DeepSeekWorkTime.UI
{
    internal sealed class WidgetForm : Form
    {
        private const int LogicalWidth = 340;
        private const int LogicalHeight = 230;
        private const int LogicalEdgeMargin = 16;

        private readonly Timer _timer;
        private readonly HolidayCalendar _holidays;
        private WidgetRenderer _renderer;
        private WorkTimeState _state;
        private bool _closeHover;
        private bool _initialPositionApplied;

        public WidgetForm()
        {
            _holidays = HolidayCalendar.Empty;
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

            float scale = GetWindowDpi(Handle) / 96f;
            _renderer.SetScale(scale);
            Size = ScaledSize(scale);
            ApplyInitialPosition();
            UpdateState();
            ScheduleNextTick();
            _timer.Start();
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

            _renderer.Paint(e.Graphics, ClientSize, _state, _closeHover);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            SetCloseHover(_renderer.CloseButtonBounds.Contains(e.X, e.Y));
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            SetCloseHover(false);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button == MouseButtons.Left && !_renderer.CloseButtonBounds.Contains(e.X, e.Y))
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

            if (e.Button == MouseButtons.Left && _renderer.CloseButtonBounds.Contains(e.X, e.Y))
            {
                Close();
            }
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);

            if (m.Msg == NativeMethods.WmDpiChanged && m.LParam != IntPtr.Zero)
            {
                int newDpi = (int)(m.WParam.ToInt64() & 0xFFFF);
                if (newDpi > 0)
                {
                    NativeMethods.Rect suggested = (NativeMethods.Rect)Marshal.PtrToStructure(
                        m.LParam,
                        typeof(NativeMethods.Rect));
                    float scale = newDpi / 96f;
                    _renderer.SetScale(scale);
                    Size scaledSize = ScaledSize(scale);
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

        private void UpdateState()
        {
            _state = WorkTimeEngine.Calculate(
                DateTimeOffset.UtcNow,
                _holidays,
                TimeZoneInfo.Local);
        }

        private void ScheduleNextTick()
        {
            int millisecondsUntilNextSecond = 1000 - DateTime.UtcNow.Millisecond;
            _timer.Interval = Math.Max(20, millisecondsUntilNextSecond + 15);
        }

        private void ApplyInitialPosition()
        {
            if (_initialPositionApplied)
            {
                return;
            }

            _initialPositionApplied = true;
            Rectangle workingArea = Screen.PrimaryScreen.WorkingArea;
            int margin = (int)Math.Round(LogicalEdgeMargin * _renderer.Scale);
            Location = new Point(
                workingArea.Right - Width - margin,
                workingArea.Bottom - Height - margin);
        }

        private static Size ScaledSize(float scale)
        {
            return new Size(
                (int)Math.Round(LogicalWidth * scale),
                (int)Math.Round(LogicalHeight * scale));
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

        private void SetCloseHover(bool hover)
        {
            if (_closeHover == hover)
            {
                return;
            }

            _closeHover = hover;
            Cursor = hover ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }
}
