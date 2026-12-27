using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using TariffGlow.Infrastructure;
using TariffGlow.Settings;
using TariffGlow.Updates;
using TariffGlow.WorkTime;

namespace TariffGlow.UI
{
    internal sealed class WidgetForm : Form
    {
        public const string WindowTitle = "TariffGlow";

        private readonly AppPaths _paths;
        private readonly Timer _timer;
        private readonly HolidayLoader _holidayLoader;
        private readonly HolidayRefreshScheduler _holidayScheduler;
        private readonly UpdateService _updateService;
        private readonly UpdateScheduler _updateScheduler;
        private readonly SettingsStore _settingsStore;
        private readonly WidgetSettings _settings;
        private readonly AutostartService _autostart;
        private readonly ToolTip _toolTip;
        private HolidayCalendar _holidays;
        private WidgetRenderer _renderer;
        private WorkTimeState _state;
        private Bitmap _paintSurface;
        private bool _autostartEnabled;
        private WidgetControl _hoveredControl;
        private UpdateCandidate _availableUpdate;
        private bool _updateBusy;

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

            _paths = paths;
            _settingsStore = new SettingsStore(paths);
            _settings = _settingsStore.Load();
            _autostart = new AutostartService(
                new WindowsRunRegistry(),
                Application.ExecutablePath,
                AppLog.Write);
            _holidayLoader = new HolidayLoader(
                paths,
                delegate { return DateTimeOffset.UtcNow; },
                HolidayHttp.Get,
                AppLog.Write);
            _holidays = _holidayLoader.LoadLocal();
            _holidayScheduler = new HolidayRefreshScheduler(
                _holidayLoader,
                OnHolidaysRefreshed,
                AppLog.Write);
            _updateService = new UpdateService(
                UpdateService.DefaultManifestUrl,
                typeof(WidgetForm).Assembly.GetName().Version,
                UpdateInstallation.Detect(Application.ExecutablePath),
                UpdateHttp.GetString,
                UpdateHttp.Download,
                AuthenticodeSignatureVerifier.Verify,
                paths.UpdatesDirectory);
            _updateScheduler = new UpdateScheduler(
                _updateService.Check,
                OnUpdateChecked,
                AppLog.Write);
            _renderer = new WidgetRenderer(1f);
            _toolTip = new ToolTip();
            _toolTip.ShowAlways = true;
            _toolTip.InitialDelay = 300;
            _toolTip.ReshowDelay = 100;
            _timer = new Timer();
            _timer.Tick += OnTimerTick;

            Text = WindowTitle;
            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch (ArgumentException)
            {
            }
            catch (System.IO.FileNotFoundException)
            {
            }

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

            // Состояние нужно до любых изменений размера/позиции: WM_DPICHANGED
            // может прийти в процессе переноса окна и вызвать отрисовку.
            UpdateState();
            ApplyScale(GetWindowDpi(Handle) / 96f);
            ApplyInitialPosition();
            _autostartEnabled = _autostart.SynchronizeOnStartup();
            ScheduleNextTick();
            _timer.Start();
            _holidayScheduler.Start();
            _updateScheduler.Start();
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
            if (_state == null)
            {
                UpdateState();
            }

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
                    new WidgetViewState(
                        _state,
                        _settings.UseUtc,
                        _settings.Theme,
                        _autostartEnabled,
                        _hoveredControl,
                        GetUpdateNoticeText()));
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
                !WidgetLayout.IsOverControl(
                    _renderer.Scale,
                    e.X,
                    e.Y,
                    _availableUpdate != null))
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

            switch (WidgetLayout.HitTest(
                _renderer.Scale,
                e.X,
                e.Y,
                _availableUpdate != null))
            {
                case WidgetControl.Close:
                    Close();
                    break;
                case WidgetControl.Theme:
                    ToggleTheme();
                    break;
                case WidgetControl.Utc:
                    ToggleUtc();
                    break;
                case WidgetControl.Autostart:
                    ToggleAutostart();
                    break;
                case WidgetControl.Update:
                    BeginUpdate();
                    break;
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

                if (_holidayScheduler != null)
                {
                    _holidayScheduler.Dispose();
                }

                if (_updateScheduler != null)
                {
                    _updateScheduler.Dispose();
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

        private void OnHolidaysRefreshed(HolidayCalendar updated)
        {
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

        private string GetUpdateNoticeText()
        {
            if (_availableUpdate == null)
            {
                return null;
            }

            return _updateBusy
                ? "Загрузка обновления…"
                : "Обновление " + _availableUpdate.VersionText;
        }

        private void OnUpdateChecked(UpdateCandidate candidate)
        {
            RunOnUi(delegate
            {
                if (_updateBusy)
                {
                    return;
                }

                _availableUpdate = candidate;
                UpdateHoverSafe();
                PaintLayeredWindow();
            });
        }

        private void BeginUpdate()
        {
            if (_availableUpdate == null || _updateBusy)
            {
                return;
            }

            UpdateCandidate candidate = _availableUpdate;
            string text =
                "Доступна версия " + candidate.VersionText + "." +
                Environment.NewLine + Environment.NewLine +
                "Обновить сейчас? Приложение закроется, загрузит обновление " +
                "и перезапустится.";

            DialogResult answer = MessageBox.Show(
                this,
                text,
                WindowTitle,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes)
            {
                return;
            }

            _updateBusy = true;
            PaintLayeredWindow();
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                DownloadAndApply(candidate);
            });
        }

        private void DownloadAndApply(UpdateCandidate candidate)
        {
            try
            {
                string sourcePath = _updateService.DownloadAndVerify(candidate);
                UpdateApplier.Start(
                    candidate,
                    sourcePath,
                    _updateService.Mode,
                    Application.ExecutablePath,
                    _paths.UpdatesDirectory,
                    AppLog.Write);

                RunOnUi(delegate
                {
                    Close();
                });
            }
            catch (Exception exception)
            {
                AppLog.Error("Не удалось обновить TariffGlow", exception);
                RunOnUi(delegate
                {
                    _updateBusy = false;
                    PaintLayeredWindow();
                    MessageBox.Show(
                        this,
                        "Не удалось обновить TariffGlow: " + exception.Message +
                        Environment.NewLine + Environment.NewLine +
                        "Подробности: " + _paths.LogFilePath,
                        WindowTitle,
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                });
            }
        }

        private void RunOnUi(Action action)
        {
            try
            {
                if (IsDisposed || !IsHandleCreated)
                {
                    return;
                }

                BeginInvoke(action);
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void UpdateHoverSafe()
        {
            if (!IsHandleCreated)
            {
                return;
            }

            Point client = PointToClient(Cursor.Position);
            UpdateHover(client.X, client.Y);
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
            float primaryScale = _renderer.Scale;
            List<ScreenWorkingArea> workingAreas = new List<ScreenWorkingArea>();
            foreach (Screen screen in Screen.AllScreens)
            {
                workingAreas.Add(new ScreenWorkingArea(
                    screen.WorkingArea,
                    GetScreenScale(screen.WorkingArea, primaryScale)));
            }

            Location = WindowPlacement.ResolveForScreens(
                _settings.GetSavedPosition(),
                primaryArea,
                primaryScale,
                workingAreas,
                WidgetLayout.EdgeMargin,
                WidgetLayout.ScaledSize);
        }

        private Size ApplyScale(float scale)
        {
            _renderer.SetScale(scale);
            Size size = WidgetLayout.ScaledSize(scale);
            Size = size;
            return size;
        }

        private static float GetScreenScale(Rectangle bounds, float fallbackScale)
        {
            try
            {
                NativeMethods.Rect rect = new NativeMethods.Rect();
                rect.Left = bounds.Left;
                rect.Top = bounds.Top;
                rect.Right = bounds.Right;
                rect.Bottom = bounds.Bottom;
                IntPtr monitor = NativeMethods.MonitorFromRect(
                    ref rect,
                    NativeMethods.MonitorDefaultToNearest);
                if (monitor != IntPtr.Zero)
                {
                    uint dpiX;
                    uint dpiY;
                    if (NativeMethods.GetDpiForMonitor(
                        monitor,
                        NativeMethods.MdtEffectiveDpi,
                        out dpiX,
                        out dpiY) == 0 && dpiX >= 48)
                    {
                        return dpiX / 96f;
                    }
                }
            }
            catch (EntryPointNotFoundException)
            {
            }
            catch (DllNotFoundException)
            {
            }

            return fallbackScale;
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
            if (desired)
            {
                AutostartPathCheck pathCheck;
                try
                {
                    pathCheck = AutostartPathPolicy.CheckCurrent(Application.ExecutablePath);
                }
                catch (Exception exception)
                {
                    string pathError =
                        "Не удалось проверить путь для автозапуска: " + exception.Message;
                    AppLog.Write(pathError);
                    ShowAutostartError(pathError);
                    return;
                }

                if (!pathCheck.IsAllowed)
                {
                    AppLog.Write(pathCheck.Message);
                    ShowAutostartError(
                        pathCheck.Message +
                        Environment.NewLine +
                        Environment.NewLine +
                        "Текущий путь: " + Application.ExecutablePath);
                    return;
                }
            }

            AutostartOperationResult result = _autostart.SetEnabled(desired);
            if (!result.Succeeded)
            {
                ShowAutostartError(result.ErrorMessage);
            }

            _autostartEnabled = result.IsEnabled;
            PaintLayeredWindow();
        }

        private void ShowAutostartError(string message)
        {
            string text = string.IsNullOrEmpty(message)
                ? "Не удалось изменить автозапуск."
                : message;

            if (_paths != null && !string.IsNullOrEmpty(_paths.LogFilePath))
            {
                text += Environment.NewLine + Environment.NewLine +
                    "Подробности: " + _paths.LogFilePath;
            }

            MessageBox.Show(
                this,
                text,
                WindowTitle,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        private void ToggleTheme()
        {
            _settings.Theme = WidgetThemeRules.Next(_settings.Theme);
            SaveSettings();
            PaintLayeredWindow();

            if (_hoveredControl == WidgetControl.Theme)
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
            _settings.SetSavedPosition(WindowPlacement.PositionToSave(
                WindowState == FormWindowState.Normal,
                Location,
                RestoreBounds));
            _settingsStore.TrySave(_settings);
        }

        private void UpdateHover(int x, int y)
        {
            WidgetControl hovered = WidgetLayout.HitTest(
                _renderer.Scale,
                x,
                y,
                _availableUpdate != null);
            bool themeHoverChanged =
                (_hoveredControl == WidgetControl.Theme) != (hovered == WidgetControl.Theme);
            bool changed = _hoveredControl != hovered;

            _hoveredControl = hovered;
            Cursor = hovered != WidgetControl.None ? Cursors.Hand : Cursors.Default;

            if (themeHoverChanged)
            {
                if (hovered == WidgetControl.Theme)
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
