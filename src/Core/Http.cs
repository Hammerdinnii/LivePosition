using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace LivePosition.Core
{
    internal static class Http
    {
        private static readonly HttpClient Client = Create();
        private static readonly JsonSerializer Serializer = new JsonSerializer { NullValueHandling = NullValueHandling.Ignore };

        private static HttpClient Create()
        {
            var handler = new HttpClientHandler();
            if (handler.SupportsAutomaticDecompression)
                handler.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(12) };
            client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "LivePosition/1.3.0");
            return client;
        }

        public static async Task<T> GetAsync<T>(string url, CancellationToken token)
        {
            using (var response = await Client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false))
            {
                if (response.StatusCode == HttpStatusCode.NotFound) throw new BoardNotFoundException();
                if ((int)response.StatusCode == 429)
                {
                    double wait = response.Headers.RetryAfter?.Delta?.TotalSeconds ?? 10;
                    throw new RateLimitedException { RetryAfterSeconds = wait };
                }
                response.EnsureSuccessStatusCode();
                using (var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                using (var reader = new JsonTextReader(new StreamReader(stream)))
                    return Serializer.Deserialize<T>(reader);
            }
        }
    }
}
