using BPSystem.Models;

namespace BPSystem.ViewModels
{
    public class BillSearchViewModel
    {
        public int? SelectedBillerId { get; set; }
        public string Query { get; set; }
        public List<Biller> Billers { get; set; } = new();
        public List<Bill> Results { get; set; } = new();

        public bool WrongFormat { get; set; }
        public bool NoBills { get; set; }

        public string BillerName { get; set; }
        public string ServiceType { get; set; }
    }
}
