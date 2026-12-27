using System;
using System.IO;
using System.Net;
using System.Text;

namespace TariffGlow.Updates
{
    /// <summary>
    /// HTTPS-загрузка манифеста и файлов обновления. Перенаправления GitHub
    /// разрешены, но итоговый адрес тоже должен быть HTTPS.
    /// </summary>
    public static class UpdateHttp
    {
        private const int TimeoutMilliseconds = 30000;
        private const int MaximumRedirects = 5;

        public static bool IsHttpsUrl(string url)
        {
            Uri uri;
            return !string.IsNullOrEmpty(url) &&
                Uri.TryCreate(url, UriKind.Absolute, out uri) &&
                string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
        }

        public static string GetString(string url)
        {
            HttpWebRequest request = CreateRequest(url, "application/json");
            try
            {
                using (WebResponse response = request.GetResponse())
                {
                    EnsureHttpsResponse(response, url);
                    using (Stream stream = response.GetResponseStream())
                    {
                        if (stream == null)
                        {
                            return string.Empty;
                        }

                        using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, true))
                        {
                            return reader.ReadToEnd();
                        }
                    }
                }
            }
            catch (WebException exception)
            {
                throw CreateFailure("Не удалось получить данные обновления", url, exception);
            }
        }

        public static void Download(string url, string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
            {
                throw new ArgumentException("Не задан путь для файла обновления.", "filePath");
            }

            HttpWebRequest request = CreateRequest(url, "*/*");
            string directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            try
            {
                using (WebResponse response = request.GetResponse())
                {
                    EnsureHttpsResponse(response, url);
                    using (Stream input = response.GetResponseStream())
                    {
                        if (input == null)
                        {
                            throw new IOException("Сервер обновления вернул пустой ответ.");
                        }

                        using (FileStream output = new FileStream(
                            filePath,
                            FileMode.Create,
                            FileAccess.Write,
                            FileShare.None))
                        {
                            input.CopyTo(output);
                        }
                    }
                }
            }
            catch (WebException exception)
            {
                TryDelete(filePath);
                throw CreateFailure("Не удалось загрузить обновление", url, exception);
            }
            catch (IOException)
            {
                TryDelete(filePath);
                throw;
            }
        }

        private static HttpWebRequest CreateRequest(string url, string accept)
        {
            Uri uri;
            if (string.IsNullOrEmpty(url) ||
                !Uri.TryCreate(url, UriKind.Absolute, out uri) ||
                !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Загрузка обновления разрешена только по HTTPS.");
            }

            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            }
            catch (NotSupportedException)
            {
            }

            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(uri);
            request.Method = "GET";
            request.Accept = accept;
            request.UserAgent = "TariffGlow/1.0";
            request.Timeout = TimeoutMilliseconds;
            request.ReadWriteTimeout = TimeoutMilliseconds;
            request.AllowAutoRedirect = true;
            request.MaximumAutomaticRedirections = MaximumRedirects;
            request.UseDefaultCredentials = false;
            request.Credentials = null;
            request.KeepAlive = false;
            return request;
        }

        private static void EnsureHttpsResponse(WebResponse response, string originalUrl)
        {
            if (response.ResponseUri == null)
            {
                return;
            }

            if (!string.Equals(
                response.ResponseUri.Scheme,
                Uri.UriSchemeHttps,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new IOException(
                    "Перенаправление с " + originalUrl + " привело к небезопасному адресу " +
                    response.ResponseUri + ".");
            }
        }

        private static IOException CreateFailure(
            string prefix,
            string url,
            WebException exception)
        {
            HttpWebResponse response = exception.Response as HttpWebResponse;
            if (response != null)
            {
                using (response)
                {
                    return new IOException(
                        prefix + " (HTTP " + (int)response.StatusCode + "): " + url,
                        exception);
                }
            }

            return new IOException(prefix + ": " + url + " — " + exception.Message, exception);
        }

        private static void TryDelete(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
