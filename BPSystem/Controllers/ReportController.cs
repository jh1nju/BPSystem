using BPSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace BPSystem.Controllers
{
    [Authorize(Roles = "Admin, Tester")]
    public class ReportController : Controller
    {
        private readonly BillsPaymentDBContext _context;
        public ReportController(BillsPaymentDBContext context)
        {
            _context = context;
        }
        public IActionResult Index()
        {
            string sql = @"
                        SELECT 
                        bl.BillerName,
                        COUNT(b.BillId) AS BillCount,
                        COALESCE(SUM(b.AmountDue), 0) AS TotalAmount
                        FROM Bill b
                        INNER JOIN Biller bl ON b.BillerId = bl.BillerId
                        WHERE bl.ServiceType = 'Network'
                        GROUP BY bl.BillerName
                        ORDER BY bl.BillerName;
                            ";

            var report = _context.networkBillsReportViewModel.FromSqlRaw(sql).ToList();
            return View(report);

        }
    }
}
