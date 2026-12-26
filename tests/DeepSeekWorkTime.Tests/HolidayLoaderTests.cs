using System;
using System.Collections.Generic;
using System.IO;
using DeepSeekWorkTime.Infrastructure;
using DeepSeekWorkTime.WorkTime;

namespace DeepSeekWorkTime.Tests
{
    internal static class HolidayLoaderTests
    {
        private static readonly DateTimeOffset BaseTime =
            new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

        public static void Register(List<TestCase> tests)
        {
            tests.Add(new TestCase(
                "Загрузчик запрашивает текущий и следующий год через jsDelivr и кэширует Государственные праздники Китая по годам",
                RefreshLoadsCurrentAndNextYearFromJsDelivrAndCaches));
            tests.Add(new TestCase(
                "Свежий кэш используется без сетевых запросов",
                RefreshSkipsNetworkWhenCacheIsFresh));
            tests.Add(new TestCase(
                "При ошибке jsDelivr загрузчик использует запасной raw GitHub и пишет ошибку в лог",
                RefreshFallsBackToRawGitHub));
            tests.Add(new TestCase(
                "Устаревший кэш используется при ошибке сети и имеет приоритет над встроенным списком",
                RefreshFallsBackToStaleCache));
            tests.Add(new TestCase(
                "Битый JSON и неполные поля не роняют загрузчик: используется встроенный список, ошибка в логе",
                RefreshFallsBackToEmbeddedOnBrokenJson));
            tests.Add(new TestCase(
                "Таймаут сети не роняет загрузчик: используется встроенный список, ошибка в логе",
                RefreshFallsBackToEmbeddedOnTimeout));
            tests.Add(new TestCase(
                "Локальный снимок Государственных праздников Китая не обращается к сети и использует кэш или встроенный список",
                LoadLocalUsesCacheOrEmbeddedWithoutNetwork));
            tests.Add(new TestCase(
                "Для года без кэша, сети и встроенных данных загрузчик не падает и не добавляет Государственные праздники Китая",
                UnknownYearFallsBackToNoHolidays));
            tests.Add(new TestCase(
                "Кэш ровно 24 часа считается свежим, а после срока свежести загрузчик снова идёт в сеть",
                CacheFreshnessBoundaryIsCovered));
            tests.Add(new TestCase(
                "Планировщик обновляет Государственные праздники Китая раз в сутки с запасом сверх срока свежести кэша",
                SchedulerRefreshesWithMarginAndLogsFailures));
        }

        private static void RefreshLoadsCurrentAndNextYearFromJsDelivrAndCaches()
        {
            using (TempDirectory temp = TestFiles.CreateTempDirectory())
            {
                FakeHttp http = new FakeHttp(RespondWithFixtures);
                List<string> log = new List<string>();
                HolidayLoader loader = CreateLoader(temp, delegate { return BaseTime; }, http.Get, log.Add);

                HolidayCalendar calendar = loader.Refresh();

                TestAssert.True(calendar.IsHoliday(new DateTime(2026, 2, 17)), "Государственный праздник Китая 2026 года из сети");
                TestAssert.True(!calendar.IsHoliday(new DateTime(2026, 2, 14)), "Перенесённый рабочий день 2026 года не Государственный праздник Китая");
                TestAssert.True(calendar.IsHoliday(new DateTime(2027, 2, 8)), "Государственный праздник Китая 2027 года из сети");
                TestAssert.True(!calendar.IsHoliday(new DateTime(2027, 2, 14)), "Перенесённый рабочий день 2027 года не Государственный праздник Китая");

                TestAssert.Equal(2, http.Urls.Count, "Число запросов");
                TestAssert.Equal(
                    "https://cdn.jsdelivr.net/gh/NateScarlet/holiday-cn@master/2026.json",
                    http.Urls[0],
                    "Адрес 2026 года");
                TestAssert.Equal(
                    "https://cdn.jsdelivr.net/gh/NateScarlet/holiday-cn@master/2027.json",
                    http.Urls[1],
                    "Адрес 2027 года");

                string cache2026 = TestFiles.HolidayCacheFile(temp.Path, 2026);
                string cache2027 = TestFiles.HolidayCacheFile(temp.Path, 2027);
                TestAssert.True(File.Exists(cache2026), "Кэш 2026 года создан");
                TestAssert.True(File.Exists(cache2027), "Кэш 2027 года создан");
                TestAssert.Equal(
                    TestFiles.ReadFixture("2026.json"),
                    File.ReadAllText(cache2026),
                    "Кэш 2026 года содержит исходный JSON");
            }
        }

        private static void RefreshSkipsNetworkWhenCacheIsFresh()
        {
            using (TempDirectory temp = TestFiles.CreateTempDirectory())
            {
                List<string> log = new List<string>();
                HolidayLoader seed = CreateLoader(temp, delegate { return BaseTime; }, new FakeHttp(RespondWithFixtures).Get, log.Add);
                seed.Refresh();

                FakeHttp http = new FakeHttp(
                    delegate { throw new InvalidOperationException("Сеть не должна вызываться при свежем кэше."); });
                HolidayLoader loader = CreateLoader(temp, delegate { return BaseTime.AddHours(23); }, http.Get, log.Add);

                HolidayCalendar calendar = loader.Refresh();

                TestAssert.Equal(0, http.Urls.Count, "Запросы в сеть при свежем кэше");
                TestAssert.True(calendar.IsHoliday(new DateTime(2026, 2, 17)), "Государственный праздник Китая 2026 года из свежего кэша");
                TestAssert.True(calendar.IsHoliday(new DateTime(2027, 2, 8)), "Государственный праздник Китая 2027 года из свежего кэша");
                TestAssert.True(!calendar.IsHoliday(new DateTime(2026, 2, 14)), "Перенесённый рабочий день не попадает в кэш Государственных праздников Китая");
            }
        }

        private static void RefreshFallsBackToRawGitHub()
        {
            using (TempDirectory temp = TestFiles.CreateTempDirectory())
            {
                FakeHttp http = new FakeHttp(
                    delegate(string url)
                    {
                        if (url.IndexOf("cdn.jsdelivr.net", StringComparison.Ordinal) >= 0)
                        {
                            return new HolidayHttpResponse(404, "Not Found");
                        }

                        return RespondWithFixtures(url);
                    });
                List<string> log = new List<string>();
                HolidayLoader loader = CreateLoader(temp, delegate { return BaseTime; }, http.Get, log.Add);

                HolidayCalendar calendar = loader.Refresh();

                TestAssert.True(calendar.IsHoliday(new DateTime(2026, 2, 17)), "Государственный праздник Китая 2026 года из raw GitHub");
                TestAssert.True(calendar.IsHoliday(new DateTime(2027, 2, 8)), "Государственный праздник Китая 2027 года из raw GitHub");
                TestAssert.Equal(4, http.Urls.Count, "Число запросов к двум источникам");
                TestAssert.Equal(
                    "https://cdn.jsdelivr.net/gh/NateScarlet/holiday-cn@master/2026.json",
                    http.Urls[0],
                    "Первый запрос — jsDelivr 2026");
                TestAssert.Equal(
                    "https://raw.githubusercontent.com/NateScarlet/holiday-cn/master/2026.json",
                    http.Urls[1],
                    "Второй запрос — raw GitHub 2026");
                TestAssert.Equal(
                    "https://cdn.jsdelivr.net/gh/NateScarlet/holiday-cn@master/2027.json",
                    http.Urls[2],
                    "Третий запрос — jsDelivr 2027");
                TestAssert.Equal(
                    "https://raw.githubusercontent.com/NateScarlet/holiday-cn/master/2027.json",
                    http.Urls[3],
                    "Четвёртый запрос — raw GitHub 2027");
                TestAssert.True(
                    LogContains(log, "404"),
                    "Ошибка 404 записана в лог");
                TestAssert.True(
                    LogContains(log, "Государственные праздники Китая"),
                    "Сообщения лога используют термин «Государственные праздники Китая»");
            }
        }

        private static void RefreshFallsBackToStaleCache()
        {
            using (TempDirectory temp = TestFiles.CreateTempDirectory())
            {
                List<string> log = new List<string>();
                HolidayLoader seed = CreateLoader(temp, delegate { return BaseTime; }, new FakeHttp(RespondWithCustomSingleDay).Get, log.Add);
                seed.Refresh();

                FakeHttp http = new FakeHttp(
                    delegate { return new HolidayHttpResponse(404, "Not Found"); });
                HolidayLoader loader = CreateLoader(temp, delegate { return BaseTime.AddHours(25); }, http.Get, log.Add);

                HolidayCalendar calendar = loader.Refresh();

                TestAssert.Equal(4, http.Urls.Count, "Запросы к обоим источникам за оба года");
                TestAssert.True(calendar.IsHoliday(new DateTime(2026, 3, 2)), "Государственный праздник Китая из устаревшего кэша 2026");
                TestAssert.True(calendar.IsHoliday(new DateTime(2027, 3, 2)), "Государственный праздник Китая из устаревшего кэша 2027");
                TestAssert.True(!calendar.IsHoliday(new DateTime(2026, 1, 1)), "Встроенный список не подменяет устаревший кэш");
                TestAssert.True(!calendar.IsHoliday(new DateTime(2027, 2, 5)), "Встроенный список 2027 не подменяет устаревший кэш");
                TestAssert.True(LogContains(log, "404"), "Ошибка сети записана в лог");
                TestAssert.True(LogContains(log, "устаревший кэш"), "Использование устаревшего кэша записано в лог");
                TestAssert.True(
                    LogContains(log, "Государственные праздники Китая"),
                    "Сообщения лога используют термин «Государственные праздники Китая»");
            }
        }

        private static void RefreshFallsBackToEmbeddedOnBrokenJson()
        {
            using (TempDirectory temp = TestFiles.CreateTempDirectory())
            {
                FakeHttp http = new FakeHttp(
                    delegate(string url)
                    {
                        return RespondByYear(url, delegate(int year)
                        {
                            if (year == 2026)
                            {
                                return new HolidayHttpResponse(200, "{\"year\":2026,\"days\":[");
                            }

                            return new HolidayHttpResponse(
                                200,
                                "{\"year\":2027,\"days\":[{\"date\":\"2027-01-01\"}]}");
                        });
                    });
                List<string> log = new List<string>();
                HolidayLoader loader = CreateLoader(temp, delegate { return BaseTime; }, http.Get, log.Add);

                HolidayCalendar calendar = loader.Refresh();

                TestAssert.True(calendar.IsHoliday(new DateTime(2026, 1, 1)), "Встроенный список 2026 года");
                TestAssert.True(calendar.IsHoliday(new DateTime(2027, 2, 5)), "Встроенный список 2027 года");
                TestAssert.True(!calendar.IsHoliday(new DateTime(2026, 1, 4)), "Перенесённый рабочий день не становится Государственным праздником Китая");
                TestAssert.True(LogContains(log, "JSON"), "Ошибка разбора JSON записана в лог");
                TestAssert.True(!File.Exists(TestFiles.HolidayCacheFile(temp.Path, 2026)), "Битый ответ не попал в кэш 2026");
                TestAssert.True(!File.Exists(TestFiles.HolidayCacheFile(temp.Path, 2027)), "Неполный ответ не попал в кэш 2027");
            }
        }

        private static void RefreshFallsBackToEmbeddedOnTimeout()
        {
            using (TempDirectory temp = TestFiles.CreateTempDirectory())
            {
                FakeHttp http = new FakeHttp(
                    delegate { throw new TimeoutException("Время ожидания истекло"); });
                List<string> log = new List<string>();
                HolidayLoader loader = CreateLoader(temp, delegate { return BaseTime; }, http.Get, log.Add);

                HolidayCalendar calendar = loader.Refresh();

                TestAssert.Equal(4, http.Urls.Count, "Таймаут пробуется для обоих источников и обоих годов");
                TestAssert.True(calendar.IsHoliday(new DateTime(2026, 2, 17)), "Встроенный список 2026 после таймаута");
                TestAssert.True(calendar.IsHoliday(new DateTime(2027, 2, 8)), "Встроенный список 2027 после таймаута");
                TestAssert.True(LogContains(log, "Время ожидания"), "Таймаут записан в лог");
            }
        }

        private static void LoadLocalUsesCacheOrEmbeddedWithoutNetwork()
        {
            using (TempDirectory temp = TestFiles.CreateTempDirectory())
            {
                List<string> log = new List<string>();
                HolidayLoader seed = CreateLoader(temp, delegate { return BaseTime; }, new FakeHttp(RespondWithCustomSingleDay).Get, log.Add);
                seed.Refresh();

                FakeHttp http = new FakeHttp(
                    delegate { throw new InvalidOperationException("Локальный снимок не должен ходить в сеть."); });
                HolidayLoader loader = CreateLoader(temp, delegate { return BaseTime.AddHours(100); }, http.Get, log.Add);

                HolidayCalendar cached = loader.LoadLocal();

                TestAssert.Equal(0, http.Urls.Count, "Запросы в сеть при локальном снимке из кэша");
                TestAssert.True(cached.IsHoliday(new DateTime(2026, 3, 2)), "Государственный праздник Китая 2026 из локального кэша");
                TestAssert.True(cached.IsHoliday(new DateTime(2027, 3, 2)), "Государственный праздник Китая 2027 из локального кэша");
                TestAssert.True(!cached.IsHoliday(new DateTime(2026, 1, 1)), "Локальный кэш имеет приоритет над встроенным списком");
            }

            using (TempDirectory temp = TestFiles.CreateTempDirectory())
            {
                FakeHttp http = new FakeHttp(
                    delegate { throw new InvalidOperationException("Локальный снимок не должен ходить в сеть."); });
                HolidayLoader loader = CreateLoader(temp, delegate { return BaseTime; }, http.Get, delegate { });
                HolidayCalendar embedded = loader.LoadLocal();

                TestAssert.Equal(0, http.Urls.Count, "Запросы в сеть при локальном снимке без кэша");
                TestAssert.True(embedded.IsHoliday(new DateTime(2026, 1, 1)), "Встроенный список 2026 в локальном снимке");
                TestAssert.True(embedded.IsHoliday(new DateTime(2027, 2, 5)), "Встроенный список 2027 в локальном снимке");
                TestAssert.True(!embedded.IsHoliday(new DateTime(2026, 1, 4)), "Перенесённый рабочий день не попадает в локальный снимок");
            }
        }

        private static void UnknownYearFallsBackToNoHolidays()
        {
            using (TempDirectory temp = TestFiles.CreateTempDirectory())
            {
                FakeHttp http = new FakeHttp(
                    delegate { return new HolidayHttpResponse(404, "Not Found"); });
                List<string> log = new List<string>();
                HolidayLoader loader = CreateLoader(
                    temp,
                    delegate { return new DateTimeOffset(2028, 6, 1, 12, 0, 0, TimeSpan.Zero); },
                    http.Get,
                    log.Add);

                HolidayCalendar calendar = loader.Refresh();

                TestAssert.Equal(4, http.Urls.Count, "Запросы за 2028 и 2029 годы к обоим источникам");
                TestAssert.True(!calendar.IsHoliday(new DateTime(2028, 5, 1)), "В 2028 году нет данных о Государственных праздниках Китая");
                TestAssert.True(!calendar.IsHoliday(new DateTime(2029, 1, 1)), "В 2029 году нет данных о Государственных праздниках Китая");
                TestAssert.True(!calendar.IsHoliday(new DateTime(2026, 1, 1)), "Встроенный список не добавляется для чужих лет");
                TestAssert.True(LogContains(log, "404"), "Отсутствие файлов 2028–2029 записано в лог");
            }
        }

        private static void CacheFreshnessBoundaryIsCovered()
        {
            using (TempDirectory temp = TestFiles.CreateTempDirectory())
            {
                List<string> log = new List<string>();
                HolidayLoader seed = CreateLoader(temp, delegate { return BaseTime; }, new FakeHttp(RespondWithCustomSingleDay).Get, log.Add);
                seed.Refresh();

                FakeHttp noNetwork = new FakeHttp(
                    delegate { throw new InvalidOperationException("Ровно 24 часа кэш ещё свежий."); });
                HolidayLoader freshLoader = CreateLoader(
                    temp,
                    delegate { return BaseTime.Add(HolidayLoader.CacheLifetime); },
                    noNetwork.Get,
                    log.Add);
                HolidayCalendar fresh = freshLoader.Refresh();

                TestAssert.Equal(0, noNetwork.Urls.Count, "Ровно 24 часа кэш считается свежим");
                TestAssert.True(fresh.IsHoliday(new DateTime(2026, 3, 2)), "Свежий кэш 2026 использован");

                FakeHttp staleHttp = new FakeHttp(
                    delegate { return new HolidayHttpResponse(404, "Not Found"); });
                HolidayLoader staleLoader = CreateLoader(
                    temp,
                    delegate { return BaseTime.Add(HolidayLoader.CacheLifetime).Add(TimeSpan.FromSeconds(1)); },
                    staleHttp.Get,
                    log.Add);
                HolidayCalendar stale = staleLoader.Refresh();

                TestAssert.Equal(4, staleHttp.Urls.Count, "Через секунду после срока свежести загрузчик идёт в сеть");
                TestAssert.True(stale.IsHoliday(new DateTime(2026, 3, 2)), "Устаревший кэш 2026 использован после ошибки сети");
                TestAssert.True(LogContains(log, "устаревший кэш"), "Использование устаревшего кэша записано в лог");
            }
        }

        private static void SchedulerRefreshesWithMarginAndLogsFailures()
        {
            TestAssert.True(
                HolidayRefreshScheduler.RefreshInterval > HolidayLoader.CacheLifetime,
                "Ежедневный тик планировщика с запасом больше срока свежести кэша");

            using (TempDirectory temp = TestFiles.CreateTempDirectory())
            {
                FakeHttp http = new FakeHttp(RespondWithFixtures);
                List<string> log = new List<string>();
                HolidayLoader loader = CreateLoader(temp, delegate { return BaseTime; }, http.Get, log.Add);
                HolidayCalendar updated = null;
                using (HolidayRefreshScheduler scheduler = new HolidayRefreshScheduler(
                    loader,
                    delegate(HolidayCalendar calendar) { updated = calendar; },
                    log.Add))
                {
                    scheduler.RefreshNow();
                }

                TestAssert.Equal(2, http.Urls.Count, "Планировщик запускает загрузку текущего и следующего года");
                TestAssert.True(updated != null, "Планировщик передаёт обновлённый календарь");
                TestAssert.True(updated.IsHoliday(new DateTime(2026, 2, 17)), "Обновлённый календарь содержит Государственный праздник Китая");
                TestAssert.Equal(0, log.Count, "Успешное обновление не пишет ошибок");
            }

            using (TempDirectory temp = TestFiles.CreateTempDirectory())
            {
                List<string> log = new List<string>();
                HolidayLoader loader = CreateLoader(
                    temp,
                    delegate { throw new InvalidOperationException("Часы недоступны"); },
                    new FakeHttp(RespondWithFixtures).Get,
                    log.Add);
                using (HolidayRefreshScheduler scheduler = new HolidayRefreshScheduler(
                    loader,
                    delegate { throw new InvalidOperationException("Обновление интерфейса недоступно"); },
                    log.Add))
                {
                    scheduler.RefreshNow();
                }

                TestAssert.True(
                    LogContains(log, "Не удалось обновить Государственные праздники Китая"),
                    "Ошибка планировщика записана в лог");
            }
        }

        private static HolidayLoader CreateLoader(
            TempDirectory temp,
            Func<DateTimeOffset> utcNow,
            HolidayHttpFetcher fetch,
            Action<string> log)
        {
            return new HolidayLoader(new AppPaths(temp.Path), utcNow, fetch, log);
        }

        private static HolidayHttpResponse RespondByYear(string url, Func<int, HolidayHttpResponse> forYear)
        {
            if (url.EndsWith("/2026.json", StringComparison.Ordinal))
            {
                return forYear(2026);
            }

            if (url.EndsWith("/2027.json", StringComparison.Ordinal))
            {
                return forYear(2027);
            }

            return new HolidayHttpResponse(404, string.Empty);
        }

        private static HolidayHttpResponse RespondWithCustomSingleDay(string url)
        {
            return RespondByYear(url, delegate(int year)
            {
                return new HolidayHttpResponse(
                    200,
                    "{\"year\":" + year + ",\"days\":[{\"date\":\"" + year + "-03-02\",\"isOffDay\":true}]}");
            });
        }

        private static bool LogContains(List<string> log, string fragment)
        {
            foreach (string message in log)
            {
                if (message.IndexOf(fragment, StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static HolidayHttpResponse RespondWithFixtures(string url)
        {
            return RespondByYear(url, delegate(int year)
            {
                return new HolidayHttpResponse(200, TestFiles.ReadFixture(year + ".json"));
            });
        }

        private sealed class FakeHttp
        {
            private readonly Func<string, HolidayHttpResponse> _handler;

            public List<string> Urls { get; private set; }

            public FakeHttp(Func<string, HolidayHttpResponse> handler)
            {
                _handler = handler;
                Urls = new List<string>();
            }

            public HolidayHttpResponse Get(string url)
            {
                Urls.Add(url);
                return _handler(url);
            }
        }
    }
}
