using BPSystem.Data.Configurations;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace BPSystem.Services.Payment
{
    public class PayPalClient
    {
        private readonly HttpClient _http;
        private readonly PayPalAccessTokenService _tokenSvc;
        private readonly PayPalOptions _opts;

        public PayPalClient(HttpClient http, PayPalAccessTokenService tokenSvc, IOptions<PayPalOptions> opts)
        {
            _http = http;
            _tokenSvc = tokenSvc;
            _opts = opts.Value;
        }

        private string ApiBase => _opts.Environment?.Equals("live", StringComparison.OrdinalIgnoreCase) == true
            ? "https://api-m.paypal.com"
            : "https://api-m.sandbox.paypal.com";

        private async Task SetAuthAsync()
        {
            var token = await _tokenSvc.GetTokenAsync();
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        public async Task<JsonDocument> CreateOrderAsync(decimal amount, string referenceId = "PU-1", string description = null, string returnUrl = null, string cancelUrl = null)
        {
            await SetAuthAsync();

            var body = new
            {
                intent = "CAPTURE",
                purchase_units = new[]
                {
                    new { reference_id = referenceId, description, amount = new { currency_code = _opts.Currency, value = amount.ToString("0.00") } }
                },
                application_context = new { return_url = returnUrl, cancel_url = cancelUrl }
            };

            var req = new HttpRequestMessage(HttpMethod.Post, $"{ApiBase}/v2/checkout/orders");
            req.Headers.Add("PayPal-Request-Id", Guid.NewGuid().ToString());
            req.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

            var res = await _http.SendAsync(req);
            res.EnsureSuccessStatusCode();
            return JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        }

        public async Task<JsonDocument> CaptureOrderAsync(string orderId)
        {
            await SetAuthAsync();

            var req = new HttpRequestMessage(HttpMethod.Post, $"{ApiBase}/v2/checkout/orders/{orderId}/capture");
            req.Content = new StringContent("{}", Encoding.UTF8, "application/json");
            var res = await _http.SendAsync(req);
            res.EnsureSuccessStatusCode();
            return JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        }
    }
}