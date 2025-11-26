using System.ComponentModel.DataAnnotations;

namespace BPSystem.ViewModels
{
    public class NetworkBillsReportViewModel
    {
        //2, 6, 7 billerids to view
        [Key]
        public string BillerName { get; set; }
        public int BillCount { get; set; }
        public decimal TotalAmount { get; set; }


    }
}
