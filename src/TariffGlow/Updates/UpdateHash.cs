using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace TariffGlow.Updates
{
    public static class UpdateHash
    {
        public static string ComputeFileSha256(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
            {
                throw new ArgumentException("Не задан путь к файлу.", "filePath");
            }

            using (FileStream stream = File.OpenRead(filePath))
            using (SHA256 algorithm = SHA256.Create())
            {
                byte[] hash = algorithm.ComputeHash(stream);
                StringBuilder builder = new StringBuilder(hash.Length * 2);
                for (int index = 0; index < hash.Length; index++)
                {
                    builder.Append(hash[index].ToString("x2", CultureInfo.InvariantCulture));
                }

                return builder.ToString();
            }
        }

        public static bool EqualsSha256(string expected, string actual)
        {
            if (expected == null || actual == null)
            {
                return false;
            }

            string left = expected.Trim();
            string right = actual.Trim();
            if (left.Length != right.Length)
            {
                return false;
            }

            int difference = 0;
            for (int index = 0; index < left.Length; index++)
            {
                char first = char.ToLowerInvariant(left[index]);
                char second = char.ToLowerInvariant(right[index]);
                difference |= first ^ second;
            }

            return difference == 0;
        }
    }
}
