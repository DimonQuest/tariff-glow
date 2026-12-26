using System;
using System.Collections.Generic;
using DeepSeekWorkTime.WorkTime;

namespace DeepSeekWorkTime.Tests
{
    internal static class HolidayHttpTests
    {
        public static void Register(List<TestCase> tests)
        {
            tests.Add(new TestCase(
                "HTTP-загрузчик Государственных праздников Китая разрешает только HTTPS-адреса",
                RejectsNonHttpsUrls));
        }

        private static void RejectsNonHttpsUrls()
        {
            TestAssert.Throws<InvalidOperationException>(
                delegate { HolidayHttp.Get("http://example.com/2026.json"); },
                "Обычный HTTP запрещён");
            TestAssert.Throws<InvalidOperationException>(
                delegate { HolidayHttp.Get("file:///C:/temp/2026.json"); },
                "Локальный файл запрещён");
            TestAssert.Throws<InvalidOperationException>(
                delegate { HolidayHttp.Get(""); },
                "Пустой адрес запрещён");
        }
    }
}
