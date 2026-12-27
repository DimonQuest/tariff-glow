using System;
using System.Threading;

namespace TariffGlow.Infrastructure
{
    /// <summary>
    /// Named mutex для одного экземпляра приложения. Повторный запуск должен
    /// не открывать второе окно, а активировать уже существующее.
    /// </summary>
    public sealed class SingleInstanceGuard : IDisposable
    {
        private readonly Mutex _mutex;
        private readonly bool _isFirstInstance;
        private bool _disposed;

        public SingleInstanceGuard(string mutexName)
        {
            if (string.IsNullOrEmpty(mutexName))
            {
                throw new ArgumentException("Не задано имя mutex.", "mutexName");
            }

            bool createdNew;
            _mutex = new Mutex(true, mutexName, out createdNew);
            _isFirstInstance = createdNew;
        }

        public bool IsFirstInstance
        {
            get { return _isFirstInstance; }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_isFirstInstance)
            {
                try
                {
                    _mutex.ReleaseMutex();
                }
                catch (ApplicationException)
                {
                }
            }

            _mutex.Dispose();
        }
    }
}
