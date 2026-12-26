using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace DeepSeekWorkTime.WorkTime
{
    /// <summary>
    /// Ошибка разбора ответа holiday-cn. Загрузчик превращает её в запасной вариант.
    /// </summary>
    public sealed class HolidayJsonException : Exception
    {
        public HolidayJsonException(string message)
            : base(message)
        {
        }

        public HolidayJsonException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }

    /// <summary>
    /// Строгий разбор JSON holiday-cn: берутся только дни с isOffDay = true.
    /// </summary>
    public static class HolidayJsonParser
    {
        private const int MaximumDepth = 64;

        public static HolidayCalendar Parse(string json, int expectedYear)
        {
            if (json == null)
            {
                throw new HolidayJsonException("Пустой ответ.");
            }

            if (string.IsNullOrWhiteSpace(json))
            {
                throw new HolidayJsonException("Пустой ответ.");
            }

            object rootValue;
            try
            {
                rootValue = new JsonReader(json).ReadDocument();
            }
            catch (HolidayJsonException)
            {
                throw;
            }
            catch (Exception exception)
            {
                throw new HolidayJsonException("Некорректный JSON: " + exception.Message, exception);
            }

            Dictionary<string, object> root = rootValue as Dictionary<string, object>;
            if (root == null)
            {
                throw new HolidayJsonException("Корень JSON должен быть объектом.");
            }

            object yearValue;
            if (!root.TryGetValue("year", out yearValue))
            {
                throw new HolidayJsonException("В ответе нет поля year.");
            }

            int year;
            if (!TryReadYear(yearValue, out year))
            {
                throw new HolidayJsonException("Поле year должно быть целым числом.");
            }

            if (expectedYear > 0 && year != expectedYear)
            {
                throw new HolidayJsonException(
                    "Ответ относится к " + year + " году, а запрошен " + expectedYear + ".");
            }

            object daysValue;
            if (!root.TryGetValue("days", out daysValue))
            {
                throw new HolidayJsonException("В ответе нет поля days.");
            }

            List<object> days = daysValue as List<object>;
            if (days == null)
            {
                throw new HolidayJsonException("Поле days должно быть массивом.");
            }

            List<DateTime> offDays = new List<DateTime>();
            for (int index = 0; index < days.Count; index++)
            {
                Dictionary<string, object> day = days[index] as Dictionary<string, object>;
                if (day == null)
                {
                    throw new HolidayJsonException("Элемент days[" + index + "] должен быть объектом.");
                }

                object dateValue;
                if (!day.TryGetValue("date", out dateValue) || !(dateValue is string))
                {
                    throw new HolidayJsonException("В элементе days[" + index + "] нет строкового поля date.");
                }

                DateTime date;
                if (!DateTime.TryParseExact(
                    (string)dateValue,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out date))
                {
                    throw new HolidayJsonException(
                        "В элементе days[" + index + "] некорректная дата: " + (string)dateValue + ".");
                }

                object isOffDayValue;
                if (!day.TryGetValue("isOffDay", out isOffDayValue) || !(isOffDayValue is bool))
                {
                    throw new HolidayJsonException(
                        "В элементе days[" + index + "] нет логического поля isOffDay.");
                }

                if ((bool)isOffDayValue)
                {
                    offDays.Add(date.Date);
                }
            }

            return new HolidayCalendar(offDays);
        }

        private static bool TryReadYear(object value, out int year)
        {
            year = 0;
            if (!(value is long))
            {
                return false;
            }

            long number = (long)value;
            if (number < int.MinValue || number > int.MaxValue)
            {
                return false;
            }

            year = (int)number;
            return true;
        }

        private sealed class JsonReader
        {
            private readonly string _text;
            private int _index;
            private int _depth;

            public JsonReader(string text)
            {
                _text = text;
            }

            public object ReadDocument()
            {
                SkipWhitespace();
                if (_index >= _text.Length)
                {
                    throw Error("Пустой JSON.");
                }

                object value = ReadValue();
                SkipWhitespace();
                if (_index < _text.Length)
                {
                    throw Error("Лишние символы после JSON.");
                }

                return value;
            }

            private object ReadValue()
            {
                _depth++;
                if (_depth > MaximumDepth)
                {
                    throw Error("Слишком большая вложенность JSON.");
                }

                try
                {
                    SkipWhitespace();
                    if (_index >= _text.Length)
                    {
                        throw Error("Неожиданный конец JSON.");
                    }

                    char symbol = _text[_index];
                    switch (symbol)
                    {
                        case '{':
                            return ReadObject();
                        case '[':
                            return ReadArray();
                        case '"':
                            return ReadString();
                        case 't':
                            ExpectLiteral("true");
                            return true;
                        case 'f':
                            ExpectLiteral("false");
                            return false;
                        case 'n':
                            ExpectLiteral("null");
                            return null;
                        default:
                            if (symbol == '-' || (symbol >= '0' && symbol <= '9'))
                            {
                                return ReadNumber();
                            }

                            throw Error("Неожиданный символ '" + symbol + "'.");
                    }
                }
                finally
                {
                    _depth--;
                }
            }

            private Dictionary<string, object> ReadObject()
            {
                Dictionary<string, object> result = new Dictionary<string, object>(StringComparer.Ordinal);
                _index++;

                SkipWhitespace();
                if (Peek() == '}')
                {
                    _index++;
                    return result;
                }

                while (true)
                {
                    SkipWhitespace();
                    if (Peek() != '"')
                    {
                        throw Error("Ожидалось имя поля JSON.");
                    }

                    string key = ReadString();
                    SkipWhitespace();
                    if (Peek() != ':')
                    {
                        throw Error("Ожидалось ':' после имени поля.");
                    }

                    _index++;
                    object value = ReadValue();
                    if (result.ContainsKey(key))
                    {
                        throw Error("Повторяющееся поле \"" + key + "\".");
                    }

                    result[key] = value;

                    SkipWhitespace();
                    char next = Peek();
                    if (next == ',')
                    {
                        _index++;
                        continue;
                    }

                    if (next == '}')
                    {
                        _index++;
                        return result;
                    }

                    throw Error("Ожидалось ',' или '}'.");
                }
            }

            private List<object> ReadArray()
            {
                List<object> result = new List<object>();
                _index++;

                SkipWhitespace();
                if (Peek() == ']')
                {
                    _index++;
                    return result;
                }

                while (true)
                {
                    result.Add(ReadValue());
                    SkipWhitespace();
                    char next = Peek();
                    if (next == ',')
                    {
                        _index++;
                        continue;
                    }

                    if (next == ']')
                    {
                        _index++;
                        return result;
                    }

                    throw Error("Ожидалось ',' или ']'.");
                }
            }

            private string ReadString()
            {
                _index++;
                StringBuilder builder = new StringBuilder();

                while (true)
                {
                    if (_index >= _text.Length)
                    {
                        throw Error("Незавершённая строка JSON.");
                    }

                    char symbol = _text[_index++];
                    if (symbol == '"')
                    {
                        return builder.ToString();
                    }

                    if (symbol == '\\')
                    {
                        if (_index >= _text.Length)
                        {
                            throw Error("Незавершённая escape-последовательность.");
                        }

                        char escape = _text[_index++];
                        switch (escape)
                        {
                            case '"':
                                builder.Append('"');
                                break;
                            case '\\':
                                builder.Append('\\');
                                break;
                            case '/':
                                builder.Append('/');
                                break;
                            case 'b':
                                builder.Append('\b');
                                break;
                            case 'f':
                                builder.Append('\f');
                                break;
                            case 'n':
                                builder.Append('\n');
                                break;
                            case 'r':
                                builder.Append('\r');
                                break;
                            case 't':
                                builder.Append('\t');
                                break;
                            case 'u':
                                builder.Append(ReadUnicodeEscape());
                                break;
                            default:
                                throw Error("Неверная escape-последовательность.");
                        }
                    }
                    else if (symbol < 0x20)
                    {
                        throw Error("Недопустимый управляющий символ в строке JSON.");
                    }
                    else
                    {
                        builder.Append(symbol);
                    }
                }
            }

            private char ReadUnicodeEscape()
            {
                if (_index + 4 > _text.Length)
                {
                    throw Error("Незавершённая последовательность \\u.");
                }

                int value = 0;
                for (int i = 0; i < 4; i++)
                {
                    char symbol = _text[_index++];
                    int digit;
                    if (symbol >= '0' && symbol <= '9')
                    {
                        digit = symbol - '0';
                    }
                    else if (symbol >= 'a' && symbol <= 'f')
                    {
                        digit = symbol - 'a' + 10;
                    }
                    else if (symbol >= 'A' && symbol <= 'F')
                    {
                        digit = symbol - 'A' + 10;
                    }
                    else
                    {
                        throw Error("Неверная последовательность \\u.");
                    }

                    value = (value << 4) | digit;
                }

                return (char)value;
            }

            private object ReadNumber()
            {
                int start = _index;
                if (_text[_index] == '-')
                {
                    _index++;
                }

                if (_index >= _text.Length)
                {
                    throw Error("Незавершённое число JSON.");
                }

                if (_text[_index] == '0')
                {
                    _index++;
                }
                else if (_text[_index] >= '1' && _text[_index] <= '9')
                {
                    while (_index < _text.Length && IsDigit(_text[_index]))
                    {
                        _index++;
                    }
                }
                else
                {
                    throw Error("Неверное число JSON.");
                }

                bool isInteger = true;
                if (_index < _text.Length && _text[_index] == '.')
                {
                    isInteger = false;
                    _index++;
                    if (_index >= _text.Length || !IsDigit(_text[_index]))
                    {
                        throw Error("Неверная дробная часть числа JSON.");
                    }

                    while (_index < _text.Length && IsDigit(_text[_index]))
                    {
                        _index++;
                    }
                }

                if (_index < _text.Length && (_text[_index] == 'e' || _text[_index] == 'E'))
                {
                    isInteger = false;
                    _index++;
                    if (_index < _text.Length && (_text[_index] == '+' || _text[_index] == '-'))
                    {
                        _index++;
                    }

                    if (_index >= _text.Length || !IsDigit(_text[_index]))
                    {
                        throw Error("Неверная экспонента числа JSON.");
                    }

                    while (_index < _text.Length && IsDigit(_text[_index]))
                    {
                        _index++;
                    }
                }

                string token = _text.Substring(start, _index - start);
                if (isInteger)
                {
                    long integer;
                    if (!long.TryParse(
                        token,
                        NumberStyles.AllowLeadingSign,
                        CultureInfo.InvariantCulture,
                        out integer))
                    {
                        throw Error("Число JSON вне допустимого диапазона.");
                    }

                    return integer;
                }

                double number;
                if (!double.TryParse(
                    token,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out number) ||
                    double.IsInfinity(number) ||
                    double.IsNaN(number))
                {
                    throw Error("Число JSON вне допустимого диапазона.");
                }

                return number;
            }

            private void ExpectLiteral(string literal)
            {
                if (_index + literal.Length > _text.Length ||
                    string.CompareOrdinal(_text, _index, literal, 0, literal.Length) != 0)
                {
                    throw Error("Ожидалось " + literal + ".");
                }

                _index += literal.Length;
            }

            private char Peek()
            {
                if (_index >= _text.Length)
                {
                    throw Error("Неожиданный конец JSON.");
                }

                return _text[_index];
            }

            private void SkipWhitespace()
            {
                while (_index < _text.Length)
                {
                    char symbol = _text[_index];
                    if (symbol != ' ' && symbol != '\t' && symbol != '\n' && symbol != '\r')
                    {
                        return;
                    }

                    _index++;
                }
            }

            private static bool IsDigit(char symbol)
            {
                return symbol >= '0' && symbol <= '9';
            }

            private HolidayJsonException Error(string message)
            {
                return new HolidayJsonException(message + " Позиция: " + _index + ".");
            }
        }
    }
}
