using Microsoft.AspNetCore.Identity;

namespace BPSystem.Models
{
    public class AppUser: IdentityUser
    {
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public ICollection<UserBill> UserBills { get; set; }
        public ICollection<Payment> Payments { get; set; }
        public ICollection<PaymentMethod> PaymentMethods { get; set; }
    }
}
