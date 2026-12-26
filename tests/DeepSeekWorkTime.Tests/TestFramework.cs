using System;
using System.Collections.Generic;

namespace DeepSeekWorkTime.Tests
{
    internal sealed class TestCase
    {
        public string Name { get; private set; }
        public Action Run { get; private set; }

        public TestCase(string name, Action run)
        {
            Name = name;
            Run = run;
        }
    }

    internal static class TestAssert
    {
        public static void Equal<T>(T expected, T actual, string context)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new Exception(
                    context + Environment.NewLine +
                    "Ожидалось: " + Format(expected) + Environment.NewLine +
                    "Получено:  " + Format(actual));
            }
        }

        public static void True(bool condition, string context)
        {
            if (!condition)
            {
                throw new Exception(context);
            }
        }

        private static string Format(object value)
        {
            if (value == null)
            {
                return "<null>";
            }

            return value.ToString();
        }
    }
}
