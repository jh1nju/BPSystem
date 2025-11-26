using BPSystem.Data.Configurations;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace BPSystem.Services.Payment
{
    public class PayPalAccessTokenService
    {
        private readonly HttpClient _http;
        private readonly PayPalOptions _opts;
        private readonly IMemoryCache _cache;
        private const string CacheKey = "PayPalAccessToken";

        public PayPalAccessTokenService(HttpClient http, IOptions<PayPalOptions> opts, IMemoryCache cache)
        {
            _http = http;
            _opts = opts.Value;
            _cache = cache;
        }

        public async Task<string> GetTokenAsync()
        {
            if (_cache.TryGetValue(CacheKey, out string token))
                return token;

            var url = $"{_opts.ReturnBaseUrl}/v1/oauth2/token";
            var basic = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_opts.ClientId}:{_opts.ClientSecret}"));

            using var req = new HttpRequestMessage(HttpMethod.Post, url);
            req.Headers.Authorization = new AuthenticationHeaderValue("Basic", basic);
            req.Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "client_credentials" });

            var res = await _http.SendAsync(req);
            res.EnsureSuccessStatusCode();

            using var stream = await res.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(stream);
            var accessToken = doc.RootElement.GetProperty("access_token").GetString();
            var expiresIn = doc.RootElement.GetProperty("expires_in").GetInt32();

            _cache.Set(CacheKey, accessToken, TimeSpan.FromSeconds(expiresIn - 60)); 
            return accessToken!;
        }
    }
}