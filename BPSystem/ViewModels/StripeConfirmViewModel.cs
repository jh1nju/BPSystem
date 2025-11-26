namespace BPSystem.ViewModels
{
    public class StripeConfirmViewModel
    {
        public int PaymentId { get; set; }
        public string ClientSecret { get; set; }
        public decimal Amount { get; set; }
    }
}