using System;

namespace DeepSeekWorkTime.Infrastructure
{
    /// <summary>
    /// Безопасный вызов логгера: ошибка записи лога не должна ронять приложение.
    /// Общий помощник для загрузчика Государственных праздников Китая,
    /// автозапуска и планировщика обновления.
    /// </summary>
    public static class SafeLog
    {
        public static void Write(Action<string> log, string message)
        {
            if (log == null)
            {
                return;
            }

            try
            {
                log(message);
            }
            catch (Exception)
            {
            }
        }
    }
}
