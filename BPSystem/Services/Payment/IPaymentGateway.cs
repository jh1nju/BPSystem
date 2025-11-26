using System.Threading.Tasks;
using BPSystem.Models;

namespace BPSystem.Services.Payment
{
    public class PaymentInitResult
    {
        public string ExternalPaymentId { get; set; }
        public string ClientSecret { get; set; }   
        public bool RequiresRedirect { get; set; }      
        public string RedirectUrl { get; set; }       
        public string Status { get; set; }  
    }

    public interface IPaymentGateway
    {
        PaymentProvider Provider { get; }
        Task<PaymentInitResult> InitializeAsync(BPSystem.Models.Payment payment);
        Task<string> CaptureAsync(string externalPaymentId); 
        Task<bool> HandleWebhookAsync(string json, string signature); 
        Task<string> CaptureAsync(object externalPaymentId);
    }
}