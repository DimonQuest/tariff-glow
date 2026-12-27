using System;
using System.Threading;
using TariffGlow.Infrastructure;

namespace TariffGlow.Updates
{
    /// <summary>
    /// Проверяет обновления в фоне при запуске и раз в сутки.
    /// Исключения сети и разбора не должны мешать виджету.
    /// </summary>
    public sealed class UpdateScheduler : IDisposable
    {
        public static readonly TimeSpan CheckInterval = TimeSpan.FromHours(24);

        private readonly Func<UpdateCandidate> _check;
        private readonly Action<UpdateCandidate> _onChecked;
        private readonly Action<string> _log;
        private readonly object _gate = new object();
        private Timer _timer;
        private int _running;

        public UpdateScheduler(
            Func<UpdateCandidate> check,
            Action<UpdateCandidate> onChecked,
            Action<string> log)
        {
            if (check == null)
            {
                throw new ArgumentNullException("check");
            }

            if (onChecked == null)
            {
                throw new ArgumentNullException("onChecked");
            }

            if (log == null)
            {
                throw new ArgumentNullException("log");
            }

            _check = check;
            _onChecked = onChecked;
            _log = log;
        }

        public void Start()
        {
            lock (_gate)
            {
                if (_timer != null)
                {
                    return;
                }

                _timer = new Timer(OnTimerTick, null, TimeSpan.Zero, CheckInterval);
            }
        }

        public void RefreshNow()
        {
            if (Interlocked.CompareExchange(ref _running, 1, 0) != 0)
            {
                return;
            }

            try
            {
                UpdateCandidate candidate = _check();
                _onChecked(candidate);
            }
            catch (Exception exception)
            {
                SafeLog.Write(
                    _log,
                    "Не удалось проверить обновление TariffGlow: " + exception.Message);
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
