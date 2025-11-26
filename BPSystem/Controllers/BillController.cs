using BPSystem.Data;
using BPSystem.Models;
using BPSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System.Linq;
using System.Security.Claims;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace BPSystem.Controllers
{
    [Authorize]
    public class BillController : Controller
    {
        private readonly BillsPaymentDBContext _db;

        public BillController(BillsPaymentDBContext db)
        {
            _db = db;
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Search(int? billerId, string q)
        {
            var vm = new BillSearchViewModel
            {
                SelectedBillerId = billerId,
                Query = q,
                Billers = await _db.Biller
                    .OrderBy(b => b.BillerName)
                    .ToListAsync()
            };

            if (billerId.HasValue)
            {
                var biller = vm.Billers.FirstOrDefault(b => b.BillerId == billerId.Value);
                vm.BillerName = biller?.BillerName;
                vm.ServiceType = biller?.ServiceType;

                if (biller != null && !string.IsNullOrWhiteSpace(q))
                {
                    bool formatOk = ValidateAccountNumber(biller.ServiceType, q);

                    if (!formatOk)
                    {
                        vm.WrongFormat = true;
                        return View(vm);
                    }

                    vm.Results = await _db.Bill
                        .Include(b => b.Biller)
                        .Where(b => b.BillerId == biller.BillerId && b.AccountNumber == q)
                        .ToListAsync();

                    if (!vm.Results.Any())
                        vm.NoBills = true;
                }
            }

            return View(vm);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToMyAccount(int billId, int billerId, string returnQuery)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var existing = await _db.UserBills.FindAsync(userId, billId);
            if (existing != null)
            {
                TempData["Info"] = "Bill already in your account.";
            }
            else
            {
                _db.UserBills.Add(new UserBill { UserId = userId, BillId = billId });
                await _db.SaveChangesAsync();
                TempData["Success"] = "Bill added to your account.";
            }

            return RedirectToAction(nameof(Search), new { billerId, q = returnQuery });
        }

        [Authorize(Roles ="User,Tester")]
        public async Task<IActionResult> MyBills()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var userBillIds = await _db.UserBills
                .Where(ub => ub.UserId == userId)
                .Select(ub => ub.BillId)
                .ToListAsync();

            var paidIds = await _db.Payment
                .Where(p => p.UserId == userId &&
                 (p.PaymentStatus == "Paid" || p.PaymentStatus == "Completed" || p.PaymentStatus == "Cancelled"))
                .Select(p => p.BillId)
                .ToListAsync();

            var unpaidBills = await _db.Bill
                .Include(b => b.Biller)
                .Where(b => userBillIds.Contains(b.BillId))
                //&& !paidIds.Contains(b.BillId))
                .OrderBy(b => b.Biller.BillerName)
                .ToListAsync();

            return View(unpaidBills);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveFromMyAccount(int billId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var userBill = await _db.UserBills
                .FirstOrDefaultAsync(ub => ub.UserId == userId && ub.BillId == billId);

            if (userBill == null)
            {
                TempData["Info"] = "Bill already removed.";
                return RedirectToAction(nameof(MyBills));
            }

            _db.UserBills.Remove(userBill);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Bill removed from your account!.";

            return RedirectToAction(nameof(MyBills));
        }

        [Authorize(Roles ="Admin, Tester")]
        [HttpGet]
        public async Task<IActionResult> ViewAllBills(string searchString)
        {
            IQueryable<Bill> query;

            if (!string.IsNullOrWhiteSpace(searchString))
                {
                    var term = searchString.Trim();

                    // Filter bills by user's first name or full name
                    query =
                        (from b in _db.Bill
                         join ub in _db.UserBills on b.BillId equals ub.BillId
                         join u in _db.AppUsers on ub.UserId equals u.Id
                         where u.FirstName.Contains(term)
                            || ((u.FirstName ?? "") + " " + (u.LastName ?? "")).Contains(term)
                         select b)
                        .Distinct()
                        .Include(b => b.Biller)
                        .Include(b => b.Payment);
                }
                else
                {
                    // show all bills
                    query = _db.Bill
                        .Include(b => b.Biller)
                        .Include(b => b.Payment);
                }

                var bills = await query
                    .AsNoTracking()
                    .ToListAsync();

                return View(bills);
            }

        public string ViewAllBillsAJAX(string searchString)
        {
            if (string.IsNullOrWhiteSpace(searchString) || searchString.Length < 3)
            {
                return JsonConvert.SerializeObject(new List<object>());
            }

            var prefix = searchString.Trim();

            var suggestions = _db.UserBills
                .Where(ub => ub.User.FirstName.Contains(prefix))
                .Select(ub => new
                {
                    FullName = (ub.User.FirstName ?? "") + " " + (ub.User.LastName ?? "")
                })
                .Distinct()
                .OrderBy(s => s.FullName)
                .Take(10)
                .ToList();

            return JsonConvert.SerializeObject(suggestions);
        }

        [Authorize(Roles = "Admin, Tester")]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var bill = await _db.Bill
                .Include(b => b.Biller)
                .FirstOrDefaultAsync(m => m.BillId == id);
            if (bill == null) return NotFound();
            return View(bill);
        }

        // GET: /Bill/Edit/5
        [Authorize(Roles = "Admin, Tester")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var bill = await _db.Bill.FindAsync(id);
            if (bill == null) return NotFound();
            return View(bill);
        }

        // POST: /Bill/Edit/5
        [Authorize(Roles = "Admin, Tester")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("BillId,BillerId,AccountNumber,AmountDue,DueDate,Status")] Bill bill)
        {
            if (id != bill.BillId) return NotFound();

            if (!ModelState.IsValid)
                return View(bill);

            _db.Update(bill);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(ViewAllBills));
        }

        // GET: /Bill/Delete/5
        [Authorize(Roles = "Admin, Tester")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var bill = await _db.Bill
                .Include(b => b.Biller)
                .FirstOrDefaultAsync(m => m.BillId == id);
            if (bill == null) return NotFound();
            return View(bill);
        }

        // POST: /Bill/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var bill = await _db.Bill.FindAsync(id);
            if (bill != null)
            {
                _db.Bill.Remove(bill);
                await _db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(ViewAllBills));
        }

        //validation method for account numbers based on service type
        private bool ValidateAccountNumber(string serviceType, string input)
        {
            if (string.IsNullOrWhiteSpace(serviceType) || string.IsNullOrWhiteSpace(input))
                return false;

            serviceType = serviceType.Trim().ToLowerInvariant();

            switch (serviceType)
            {
                case "network":
                    return Regex.IsMatch(input, @"^[1-9]\d{6,14}$");

                case "electricity":
                    return Regex.IsMatch(input, @"^EL-\d{3}-\d{3}-\d{3}$");

                case "water":
                    return Regex.IsMatch(input, @"^WT-\d{3}-\d{3}-\d{3}$");

                case "gas":
                    return Regex.IsMatch(input, @"^GS-\d{3}-\d{3}-\d{3}$");

                case "transport":

                    return Regex.IsMatch(input, @"^TR-\d{3}-\d{3}$");

                default:
                    return false;
            }
        }
    }
}