using System;
using System.Threading;
using DeepSeekWorkTime.Infrastructure;

namespace DeepSeekWorkTime.WorkTime
{
    /// <summary>
    /// Планирует фоновое обновление Государственных праздников Китая: сразу
    /// при запуске и затем раз в сутки. Интервал больше срока свежести кэша,
    /// поэтому следующий тик гарантированно увидит устаревший кэш и обновит его.
    /// </summary>
    public sealed class HolidayRefreshScheduler : IDisposable
    {
        public static readonly TimeSpan RefreshInterval =
            HolidayLoader.CacheLifetime + TimeSpan.FromMinutes(1);

        private readonly HolidayLoader _loader;
        private readonly Action<HolidayCalendar> _onRefreshed;
        private readonly Action<string> _log;
        private readonly object _gate = new object();
        private Timer _timer;
        private int _running;

        public HolidayRefreshScheduler(
            HolidayLoader loader,
            Action<HolidayCalendar> onRefreshed,
            Action<string> log)
        {
            if (loader == null)
            {
                throw new ArgumentNullException("loader");
            }

            if (onRefreshed == null)
            {
                throw new ArgumentNullException("onRefreshed");
            }

            if (log == null)
            {
                throw new ArgumentNullException("log");
            }

            _loader = loader;
            _onRefreshed = onRefreshed;
            _log = log;
        }

        /// <summary>
        /// Запускает немедленное обновление и повтор каждые RefreshInterval.
        /// </summary>
        public void Start()
        {
            lock (_gate)
            {
                if (_timer != null)
                {
                    return;
                }

                _timer = new Timer(OnTimerTick, null, TimeSpan.Zero, RefreshInterval);
            }
        }

        /// <summary>
        /// Однократное фоновое обновление. Повторный вход во время текущего
        /// обновления игнорируется.
        /// </summary>
        public void RefreshNow()
        {
            if (Interlocked.CompareExchange(ref _running, 1, 0) != 0)
            {
                return;
            }

            try
            {
                HolidayCalendar updated = _loader.Refresh();
                _onRefreshed(updated);
            }
            catch (Exception exception)
            {
                SafeLog.Write(
                    _log,
                    "Не удалось обновить Государственные праздники Китая: " + exception.Message);
            }
            finally
            {
                Interlocked.Exchange(ref _running, 0);
            }
        }

        private void OnTimerTick(object state)
        {
            RefreshNow();
        }

        public void Dispose()
        {
            Timer timer;
            lock (_gate)
            {
                timer = _timer;
                _timer = null;
            }

            if (timer != null)
            {
                timer.Dispose();
            }
        }
    }
}
