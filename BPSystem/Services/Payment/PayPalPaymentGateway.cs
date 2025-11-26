using System;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using BPSystem.Data.Configurations;
using BPSystem.Models;

namespace BPSystem.Services.Payment
{
    public class PayPalPaymentGateway : IPaymentGateway
    {
        private readonly PayPalOptions _opts;
        private readonly HttpClient _http;

        public PayPalPaymentGateway(IOptions<PayPalOptions> opts, IHttpClientFactory factory)
        {
            _opts = opts.Value;
            _http = factory.CreateClient("PayPal");
        }

        public PaymentProvider Provider => PaymentProvider.PayPal;

        private string BaseUrl => _opts.Environment == "Live"
            ? "https://api-m.paypal.com"
            : "https://api-m.sandbox.paypal.com";

        private async Task<string> GetAccessTokenAsync()
        {
            var authValue = Convert.ToBase64String(
                System.Text.Encoding.UTF8.GetBytes($"{_opts.ClientId}:{_opts.ClientSecret}"));

            using var req = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/v1/oauth2/token");
            req.Headers.Authorization = new AuthenticationHeaderValue("Basic", authValue);
            req.Content = new FormUrlEncodedContent(new[]
            {
                new System.Collections.Generic.KeyValuePair<string,string>("grant_type","client_credentials")
            });

            var res = await _http.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                throw new Exception($"PayPal token error {res.StatusCode}: {body}");

            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.GetProperty("access_token").GetString();
        }

        public async Task<PaymentInitResult> InitializeAsync(Models.Payment payment)
        {
            var accessToken = await GetAccessTokenAsync();

            var baseReturn = _opts.ReturnBaseUrl?.TrimEnd('/');
            if (string.IsNullOrWhiteSpace(baseReturn))
                throw new InvalidOperationException("PayPalOptions.ReturnBaseUrl is not configured.");

            var returnUrl = $"{baseReturn}/Payment/PayPalReturn?paymentId={payment.PaymentId}";
            var cancelUrl = $"{baseReturn}/Payment/PayPalCancel?paymentId={payment.PaymentId}";

            var amountStr = payment.AmountPaid.ToString("F2", CultureInfo.InvariantCulture);

            var payload = new
            {
                intent = "CAPTURE",
                purchase_units = new[]
                {
                    new {
                        reference_id = $"BILL-{payment.BillId}",
                        amount = new {
                            currency_code = string.IsNullOrWhiteSpace(payment.Currency) ? "NZD" : payment.Currency,
                            value = amountStr
                        }
                    }
                },
                application_context = new
                {
                    return_url = returnUrl,
                    cancel_url = cancelUrl,
                    //brand_name = _opts.BrandName ?? "MyApp",
                    user_action = "PAY_NOW",
                    shipping_preference = "NO_SHIPPING"
                }
            };

            using var req = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/v2/checkout/orders");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            req.Content = new StringContent(JsonSerializer.Serialize(payload));
            req.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

            var res = await _http.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                throw new Exception($"PayPal order create error {res.StatusCode}: {body}");

            using var doc = JsonDocument.Parse(body);
            var orderId = doc.RootElement.GetProperty("id").GetString();
            var approveUrl = doc.RootElement.GetProperty("links")
                .EnumerateArray()
                .First(l => l.GetProperty("rel").GetString() == "approve")
                .GetProperty("href").GetString();

           
            return new PaymentInitResult
            {
                ExternalPaymentId = orderId,
                Status = null,
                RequiresRedirect = true,
                RedirectUrl = approveUrl
            };
        }

        public async Task<string> CaptureAsync(string externalPaymentId)
        {
            var accessToken = await GetAccessTokenAsync();

            using var req = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/v2/checkout/orders/{externalPaymentId}/capture");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            req.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

            var res = await _http.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();

            if (!res.IsSuccessStatusCode)
                throw new Exception($"PayPal capture error {res.StatusCode}: {body}");

            using var doc = JsonDocument.Parse(body);

            return doc.RootElement.GetProperty("status").GetString();
        }

        public Task<bool> HandleWebhookAsync(string json, string signature) => Task.FromResult(true);

        public Task<string> CaptureAsync(object externalPaymentId)
            => throw new NotImplementedException();
    }
}