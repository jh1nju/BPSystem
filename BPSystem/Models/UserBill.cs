using System.ComponentModel.DataAnnotations;

namespace BPSystem.Models
{
    public class UserBill
    {
       
        public string UserId { get; set; }
        public AppUser User { get; set; }

        public int BillId { get; set; }
        public Bill Bill { get; set; }

        public DateTime AddedAt { get; set; } = DateTime.UtcNow;

        public bool IsFavorite { get; set; } = false;
    }
}
