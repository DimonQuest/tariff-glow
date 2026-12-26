using System;
using System.Globalization;
using System.IO;
using System.Text;
using DeepSeekWorkTime.Infrastructure;

namespace DeepSeekWorkTime.WorkTime
{
    public sealed class HolidayHttpResponse
    {
        public int StatusCode { get; private set; }
        public string Body { get; private set; }

        public HolidayHttpResponse(int statusCode, string body)
        {
            StatusCode = statusCode;
            Body = body;
        }
    }

    public delegate HolidayHttpResponse HolidayHttpFetcher(string url);

    /// <summary>
    /// Загружает Государственные праздники Китая из holiday-cn, поддерживает кэш по годам
    /// и запасные варианты: свежий кэш, сеть, устаревший кэш, встроенный список,
    /// правило без Государственных праздников Китая.
    /// </summary>
    public sealed class HolidayLoader
    {
        public const string JsDelivrUrlTemplate =
            "https://cdn.jsdelivr.net/gh/NateScarlet/holiday-cn@master/{0}.json";
        public const string RawGitHubUrlTemplate =
            "https://raw.githubusercontent.com/NateScarlet/holiday-cn/master/{0}.json";
        public static readonly TimeSpan CacheLifetime = TimeSpan.FromHours(24);

        private const string HolidayTerm = "Государственные праздники Китая";

        private readonly AppPaths _paths;
        private readonly Func<DateTimeOffset> _utcNow;
        private readonly HolidayHttpFetcher _fetch;
        private readonly Action<string> _log;

        public HolidayLoader(
            AppPaths paths,
            Func<DateTimeOffset> utcNow,
            HolidayHttpFetcher fetch,
            Action<string> log)
        {
            if (paths == null)
            {
                throw new ArgumentNullException("paths");
            }

            if (utcNow == null)
            {
                throw new ArgumentNullException("utcNow");
            }

            if (fetch == null)
            {
                throw new ArgumentNullException("fetch");
            }

            if (log == null)
            {
                throw new ArgumentNullException("log");
            }

            _paths = paths;
            _utcNow = utcNow;
            _fetch = fetch;
            _log = log;
        }

        public HolidayCalendar Refresh()
        {
            return LoadYears(LoadYear);
        }

        public HolidayCalendar LoadLocal()
        {
            return LoadYears(LoadLocalYear);
        }

        private HolidayCalendar LoadYears(Func<int, DateTimeOffset, HolidayCalendar> loadYear)
        {
            DateTimeOffset now = _utcNow().ToUniversalTime();
            int currentYear = now.Year;
            HolidayCalendar first = loadYear(currentYear, now);
            HolidayCalendar second = loadYear(currentYear + 1, now);
            return HolidayCalendar.Combine(new HolidayCalendar[] { first, second });
        }

        private HolidayCalendar LoadLocalYear(int year, DateTimeOffset now)
        {
            HolidayCalendar cached;
            if (TryReadCache(year, out cached))
            {
                return cached;
            }

            return ChinaHolidayData.GetYear(year);
        }

        private HolidayCalendar LoadYear(int year, DateTimeOffset now)
        {
            HolidayCalendar cached;
            bool hasCached = TryReadCache(year, out cached);
            if (hasCached && IsFresh(year, now))
            {
                return cached;
            }

            HolidayCalendar fetched;
            if (TryFetchYear(year, now, out fetched))
            {
                return fetched;
            }

            if (hasCached)
            {
                SafeLog.Write(_log, LogPrefix(year) + "используется устаревший кэш.");
                return cached;
            }

            if (ChinaHolidayData.HasYear(year))
            {
                SafeLog.Write(_log, LogPrefix(year) + "используется встроенный список.");
                return ChinaHolidayData.GetYear(year);
            }

            SafeLog.Write(
                _log,
                LogPrefix(year) +
                "данных нет, применяется правило без Государственных праздников Китая.");
            return HolidayCalendar.Empty;
        }

        private bool TryFetchYear(int year, DateTimeOffset now, out HolidayCalendar calendar)
        {
            calendar = null;
            string[] templates = new string[] { JsDelivrUrlTemplate, RawGitHubUrlTemplate };
            foreach (string template in templates)
            {
                string url = string.Format(CultureInfo.InvariantCulture, template, year);
                HolidayHttpResponse response;
                try
                {
                    response = _fetch(url);
                }
                catch (Exception exception)
                {
                    SafeLog.Write(
                        _log,
                        LogPrefix(year) + "не удалось загрузить " + url + ": " + exception.Message);
                    continue;
                }

                if (response == null)
                {
                    SafeLog.Write(_log, LogPrefix(year) + "пустой ответ от " + url + ".");
                    continue;
                }

                if (response.StatusCode != 200)
                {
                    SafeLog.Write(
                        _log,
                        LogPrefix(year) + "источник " + url + " вернул HTTP " +
                        response.StatusCode.ToString(CultureInfo.InvariantCulture) + ".");
                    continue;
                }

                HolidayCalendar parsed;
                try
                {
                    parsed = HolidayJsonParser.Parse(response.Body, year);
                }
                catch (HolidayJsonException exception)
                {
                    SafeLog.Write(
                        _log,
                        LogPrefix(year) + "некорректный JSON из " + url + ": " + exception.Message);
                    continue;
                }

                try
                {
                    WriteCache(year, response.Body, now);
                }
                catch (Exception exception)
                {
                    SafeLog.Write(_log, LogPrefix(year) + "не удалось записать кэш: " + exception.Message);
                }

                calendar = parsed;
                return true;
            }

            return false;
        }

        private bool TryReadCache(int year, out HolidayCalendar calendar)
        {
            calendar = null;
            string path = _paths.HolidayCacheFilePath(year);
            if (!File.Exists(path))
            {
                return false;
            }

            try
            {
                string body = File.ReadAllText(path, Encoding.UTF8);
                calendar = HolidayJsonParser.Parse(body, year);
                return true;
            }
            catch (Exception exception)
            {
                SafeLog.Write(
                    _log,
                    LogPrefix(year) + "не удалось прочитать кэш " + path + ": " + exception.Message);
                calendar = null;
                return false;
            }
        }

        private bool IsFresh(int year, DateTimeOffset now)
        {
            DateTime lastWriteUtc = File.GetLastWriteTimeUtc(_paths.HolidayCacheFilePath(year));
            return now.UtcDateTime - lastWriteUtc <= CacheLifetime;
        }

        private static string LogPrefix(int year)
        {
            return HolidayTerm + " " + year.ToString(CultureInfo.InvariantCulture) + ": ";
        }

        private void WriteCache(int year, string body, DateTimeOffset now)
        {
            string path = _paths.HolidayCacheFilePath(year);
            AtomicFile.WriteAllText(path, body, new UTF8Encoding(false));
            File.SetLastWriteTimeUtc(path, now.UtcDateTime);
        }
    }
}
