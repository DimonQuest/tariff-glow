using System;
using System.Collections.Generic;

namespace TariffGlow.Tests
{
    internal static class Program
    {
        private static int Main()
        {
            List<TestCase> tests = new List<TestCase>();
            WorkTimeEngineTests.Register(tests);
            SettingsTests.Register(tests);
            ThemeTests.Register(tests);
            WindowPlacementTests.Register(tests);
            ChinaHolidayDataTests.Register(tests);
            HolidayJsonParserTests.Register(tests);
            HolidayLoaderTests.Register(tests);
            HolidayHttpTests.Register(tests);
            AutostartTests.Register(tests);
            AutostartPathTests.Register(tests);
            SingleInstanceTests.Register(tests);
            UpdateTests.Register(tests);

            int failed = 0;
            foreach (TestCase test in tests)
            {
                try
                {
                    test.Run();
                    Console.WriteLine("[PASS] " + test.Name);
                }
                catch (Exception exception)
                {
                    failed++;
                    Console.WriteLine("[FAIL] " + test.Name);
                    Console.WriteLine(Indent(exception.Message));
                }
            }

            Console.WriteLine();
            if (failed == 0)
            {
                Console.WriteLine("Все тесты пройдены: " + tests.Count + ".");
                return 0;
            }

            Console.WriteLine("Провалено тестов: " + failed + " из " + tests.Count + ".");
            return 1;
        }

        private static string Indent(string text)
        {
            return "       " + text.Replace(Environment.NewLine, Environment.NewLine + "       ");
        }
    }
}
