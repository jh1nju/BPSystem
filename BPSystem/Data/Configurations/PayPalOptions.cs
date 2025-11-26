namespace BPSystem.Data.Configurations
{
    public class PayPalOptions
    {
         public string Environment { get; set; } = "sandbox";
        public string ClientId { get; set; }
        public string ClientSecret { get; set; }
        public string ReturnBaseUrl { get; set; } = "https://localhost:7126";
        public string Currency { get; set; } = "NZD";
    }
}
