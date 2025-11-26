using BPSystem.Models;
using BPSystem.Services.Payment;
using System.Collections.Generic;
using System.Linq;

namespace BPSystem.Services.Payment
{
    public class PaymentGatewayResolver
    {
        private readonly IEnumerable<IPaymentGateway> _gateways;
        public PaymentGatewayResolver(IEnumerable<IPaymentGateway> gateways)
        {
            _gateways = gateways;
        }

        public IPaymentGateway Get(PaymentProvider provider)
            => _gateways.First(g => g.Provider == provider);
    }
}