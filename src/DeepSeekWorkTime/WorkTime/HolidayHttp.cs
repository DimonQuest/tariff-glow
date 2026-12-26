using System;
using System.IO;
using System.Net;
using System.Text;

namespace DeepSeekWorkTime.WorkTime
{
    /// <summary>
    /// HTTPS-загрузчик ответов holiday-cn. Учётные данные и пользовательские данные не передаются.
    /// </summary>
    public static class HolidayHttp
    {
        private const int TimeoutMilliseconds = 10000;

        public static HolidayHttpResponse Get(string url)
        {
            Uri uri;
            if (string.IsNullOrEmpty(url) ||
                !Uri.TryCreate(url, UriKind.Absolute, out uri) ||
                !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Загрузка Государственных праздников Китая разрешена только по HTTPS.");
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
            request.Accept = "application/json";
            request.UserAgent = "DeepSeekWorkTime/1.0";
            request.Timeout = TimeoutMilliseconds;
            request.ReadWriteTimeout = TimeoutMilliseconds;
            request.AllowAutoRedirect = false;
            request.UseDefaultCredentials = false;
            request.Credentials = null;
            request.KeepAlive = false;

            try
            {
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    return new HolidayHttpResponse((int)response.StatusCode, ReadBody(response));
                }
            }
            catch (WebException exception)
            {
                HttpWebResponse errorResponse = exception.Response as HttpWebResponse;
                if (errorResponse != null)
                {
                    using (errorResponse)
                    {
                        return new HolidayHttpResponse((int)errorResponse.StatusCode, string.Empty);
                    }
                }

                throw new IOException(
                    "Не удалось выполнить HTTPS-запрос " + uri + ": " + exception.Message,
                    exception);
            }
        }

        private static string ReadBody(HttpWebResponse response)
        {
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
}
