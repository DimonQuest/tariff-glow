using System;
using System.Collections.Generic;
using TariffGlow.Infrastructure;

namespace TariffGlow.Tests
{
    internal static class SingleInstanceTests
    {
        public static void Register(List<TestCase> tests)
        {
            tests.Add(new TestCase(
                "Повторный запуск не получает первый экземпляр",
                SecondInstanceIsNotFirst));
            tests.Add(new TestCase(
                "После закрытия первого экземпляра новый запуск снова первый",
                FirstInstanceIsAvailableAfterRelease));
        }

        private static void SecondInstanceIsNotFirst()
        {
            string name = "TariffGlowTests-" + Guid.NewGuid().ToString("N");
            using (SingleInstanceGuard first = new SingleInstanceGuard(name))
            {
                TestAssert.True(first.IsFirstInstance, "Первый экземпляр получает владение");
                using (SingleInstanceGuard second = new SingleInstanceGuard(name))
                {
                    TestAssert.True(!second.IsFirstInstance, "Второй экземпляр не получает владение");
                }

                using (SingleInstanceGuard stillSecond = new SingleInstanceGuard(name))
                {
                    TestAssert.True(!stillSecond.IsFirstInstance, "Освобождение второго экземпляра не ломает первый");
                }
            }
        }

        private static void FirstInstanceIsAvailableAfterRelease()
        {
            string name = "TariffGlowTests-" + Guid.NewGuid().ToString("N");
            using (SingleInstanceGuard first = new SingleInstanceGuard(name))
            {
                TestAssert.True(first.IsFirstInstance, "Первый экземпляр получает владение");
            }

            using (SingleInstanceGuard next = new SingleInstanceGuard(name))
            {
                TestAssert.True(next.IsFirstInstance, "После освобождения можно снова стать первым");
            }
        }
    }
}
