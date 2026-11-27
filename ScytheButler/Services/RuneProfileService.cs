using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using ScytheButler.Models.RuneProfileModels;

namespace ScytheButler.Services
{
    public class RuneProfileApiException : Exception
    {
        public HttpStatusCode StatusCode { get; private set; }

        public RuneProfileApiException(HttpStatusCode statusCode, string message)
            : base(message)
        {
            StatusCode = statusCode;
        }
    }

    public class RuneProfileService
    {
        private static readonly HttpClient Http = CreateHttpClient();
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        private static HttpClient CreateHttpClient()
        {
            var client = new HttpClient
            {
                BaseAddress = new Uri("https://api.runeprofile.com/v1/"),
                Timeout = TimeSpan.FromSeconds(20)
            };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("ScytheButler-Discord-Bot");
            return client;
        }

        public async Task<RuneProfile> GetFullProfileAsync(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("A username is required.", nameof(username));

            var path = "accounts/" + Uri.EscapeDataString(username.Trim()) + "/full";
            using (var response = await Http.GetAsync(path))
            {
                if (!response.IsSuccessStatusCode)
                {
                    throw new RuneProfileApiException(
                        response.StatusCode,
                        "RuneProfile returned HTTP " + (int)response.StatusCode + ".");
                }

                var json = await response.Content.ReadAsStringAsync();
                var profile = JsonSerializer.Deserialize<RuneProfile>(json, JsonOptions);
                if (profile == null)
                    throw new JsonException("RuneProfile returned an empty profile.");

                return profile;
            }
        }
    }
}
