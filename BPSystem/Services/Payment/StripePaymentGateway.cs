//using BPSystem.Configuration;
using BPSystem.Data.Configurations;
using BPSystem.Models;
using BPSystem.Services.Payment;
using Microsoft.Extensions.Options;
using Stripe;
using System.Threading.Tasks;

namespace BPSystem.Services.Payment
{
    public class StripePaymentGateway : IPaymentGateway
    {
        private readonly StripeOptions _opts;

        public StripePaymentGateway(IOptions<StripeOptions> opts)
        {
            _opts = opts.Value;
            StripeConfiguration.ApiKey = _opts.SecretKey;
        }

        public PaymentProvider Provider => PaymentProvider.Stripe;

        public async Task<PaymentInitResult> InitializeAsync(BPSystem.Models.Payment payment)
        {
            var service = new PaymentIntentService();

            var intent = await service.CreateAsync(new PaymentIntentCreateOptions
            {
                Amount = (long)(payment.AmountPaid * 100m),
                Currency = "nzd",
                AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions { Enabled = true }
            });

            string mappedStatus = intent.Status switch
            {
                "requires_payment_method" => "Created",
                "requires_action" => "RequiresAction",
                "succeeded" => "Completed",
                _ => "Created"
            };

            return new PaymentInitResult
            {
                ExternalPaymentId = intent.Id,
                ClientSecret = intent.ClientSecret,
                Status = mappedStatus,
                RequiresRedirect = false
            };
        }

        public Task<string> CaptureAsync(string externalPaymentId)
        {
            return Task.FromResult("Completed");
        }

        public Task<bool> HandleWebhookAsync(string json, string signature)
        {
            return Task.FromResult(true);
        }


        public Task<string> CaptureAsync(object externalPaymentId)
        {
            throw new NotImplementedException();
        }
    }
}