using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stripe;
using BPSystem.Data;
using BPSystem.Models;
using BPSystem.ViewModels;
using BPSystem.Services.Payment;

namespace BPSystem.Controllers
{
    [Authorize(Roles = "User, Tester")]
    public class PaymentController : Controller
    {
        private readonly BillsPaymentDBContext _db;
        private readonly PaymentGatewayResolver _resolver;
        private readonly PayPalPaymentGateway _paypal;


        public PaymentController(BillsPaymentDBContext db, PaymentGatewayResolver resolver, PayPalPaymentGateway paypal)
        {
            _db = db;
            _resolver = resolver;
            _paypal = paypal;
 
        }

        // Start: called via POST from MyBills
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Start(int billId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var userBillLink = await _db.UserBills.FindAsync(userId, billId);
            if (userBillLink == null)
            {
                TempData["Error"] = "Bill not in your account.";
                return RedirectToAction("MyBills", "Bill");
            }

            var bill = await _db.Bill
                .Include(b => b.Biller)
                .FirstOrDefaultAsync(b => b.BillId == billId);

            if (bill == null)
            {
                TempData["Error"] = "Bill not found.";
                return RedirectToAction("MyBills", "Bill");
            }

            var alreadyPaid = await _db.Payment
                .AnyAsync(p => p.UserId == userId
                               && p.BillId == billId
                               && (p.PaymentStatus == "Paid" || p.PaymentStatus == "Completed"));

            if (alreadyPaid)
            {
                TempData["Info"] = "Bill already paid.";
                return RedirectToAction("MyBills", "Bill");
            }

            var vm = new PaymentProviderSelectionViewModel
            {
                BillId = bill.BillId,
                Amount = bill.AmountDue,
                BillerName = bill.Biller?.BillerName
            };

            return View("SelectProvider", vm);
        }

        // Create payment and initialize gateway
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Initiate(int billId, PaymentProvider provider)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            if (provider != PaymentProvider.Stripe && provider != PaymentProvider.PayPal)
            {
                TempData["Error"] = "Invalid payment provider.";
                return RedirectToAction("MyBills", "Bill");
            }

            if (await _db.UserBills.FindAsync(userId, billId) == null)
            {
                TempData["Error"] = "Not authorized for this bill.";
                return RedirectToAction("MyBills", "Bill");
            }

            var bill = await _db.Bill.FirstOrDefaultAsync(b => b.BillId == billId);
            if (bill == null)
            {
                TempData["Error"] = "Bill missing.";
                return RedirectToAction("MyBills", "Bill");
            }

            var existingActive = await _db.Payment.AnyAsync(p =>
                p.UserId == userId && p.BillId == billId &&
                (p.PaymentStatus == "Paid" || p.PaymentStatus == "Completed" ||
                 p.PaymentStatus == "Created" || p.PaymentStatus == "RequiresAction" || p.PaymentStatus == "Processing"));

            if (existingActive)
            {
                TempData["Info"] = "A payment already exists or is in progress for this bill.";
                return RedirectToAction("MyBills", "Bill");
            }

            var payment = new Payment
            {
                BillId = bill.BillId,
                UserId = userId,
                Provider = provider,                 
                MethodOfPayment = provider.ToString(),
                AmountPaid = bill.AmountDue,
                PaymentStatus = "Pending",
                CreatedAt = DateTime.UtcNow,
                Currency = "USD"
            };

            _db.Payment.Add(payment);
            await _db.SaveChangesAsync();

            PaymentInitResult initResult;
            try
            {
                initResult = await _resolver.Get(provider).InitializeAsync(payment);
            }
            catch (Exception ex)
            {
                payment.PaymentStatus = "Failed";
                payment.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
                TempData["Error"] = $"Initialization failed: {ex.Message}";
                return RedirectToAction("MyBills", "Bill");
            }

            payment.ExternalPaymentId = initResult.ExternalPaymentId;
            payment.PaymentStatus = initResult.Status ?? payment.PaymentStatus;
            payment.TransactionReference ??= payment.ExternalPaymentId;
            payment.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            if (!string.IsNullOrEmpty(initResult.Status))
                payment.PaymentStatus = initResult.Status;

            payment.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            if (provider == PaymentProvider.PayPal && initResult.RequiresRedirect && !string.IsNullOrEmpty(initResult.RedirectUrl))
                return Redirect(initResult.RedirectUrl);

            if (provider == PaymentProvider.Stripe && !string.IsNullOrEmpty(initResult.ClientSecret))
            {
                var stripeVm = new StripeConfirmViewModel
                {
                    PaymentId = payment.PaymentId,
                    ClientSecret = initResult.ClientSecret,
                    Amount = payment.AmountPaid
                };
                return View("StripePay", stripeVm);
            }

            TempData["Success"] = "Payment initialized.";
            return RedirectToAction("MyBills", "Bill");
        }

        [Authorize]
        public async Task<IActionResult> StripeReturn(int paymentId)
        {
            var payment = await _db.Payment.FindAsync(paymentId);
            if (payment == null) return NotFound();
            if (payment.Provider != PaymentProvider.Stripe)
            {
                TempData["Error"] = "Mismatched provider.";
                return RedirectToAction("MyBills", "Bill");
            }

            try
            {
                var service = new PaymentIntentService();
                var intent = await service.GetAsync(payment.ExternalPaymentId);

                string mapped = intent.Status switch
                {
                    "succeeded" => "Paid",
                    "processing" => "Processing",
                    "requires_payment_method" => "Failed",
                    "requires_action" => "RequiresAction",
                    "canceled" => "Failed",
                    _ => "Created"
                };

                payment.PaymentStatus = mapped;
                if (mapped == "Paid" && payment.PaymentDate == null)
                    
                payment.PaymentDate = DateTime.UtcNow;
                payment.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();

                // Remove the bill from user's account if payment is Paid
                if (mapped == "Paid")
                {
                    var bill = await _db.Bill.FindAsync(payment.BillId);
                    if (bill != null)
                    {
                        bill.AmountDue = 0m;
                        bill.BillStatus = "Completed";
                        bill.BillStatus = "Paid";
                    }

                    var link = await _db.UserBills
                        .SingleOrDefaultAsync(ub => ub.UserId == payment.UserId && ub.BillId == payment.BillId);
                    if (link != null)
                    {
                        _db.UserBills.Remove(link);
                        await _db.SaveChangesAsync();
                    }
                }

                TempData["Success"] = mapped == "Paid"
                    ? "Payment completed."
                    : mapped == "Failed"
                        ? "Payment failed. Please retry."
                        : $"Stripe status: {intent.Status}";
            }
            catch (Exception ex)
            {
                payment.PaymentStatus = "Failed";
                payment.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
                TempData["Error"] = $"Stripe error: {ex.Message}";
            }

            return RedirectToAction("MyBills", "Bill");
        }

        [Authorize]
        public async Task<IActionResult> PayPalReturn(int paymentId, string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return BadRequest("Missing token");

            var payment = await _db.Payment.FindAsync(paymentId);

            if (payment == null)
                return NotFound("Payment not found");

            try
            {
                var status = await _paypal.CaptureAsync(token); 
                if (string.Equals(status, "COMPLETED", StringComparison.OrdinalIgnoreCase))
                {
                    payment.PaymentStatus = "Paid";
                    if (payment.PaymentDate == null)
                        payment.PaymentDate = DateTime.UtcNow;

                    var bill = await _db.Bill.FindAsync(payment.BillId); //setting bill amount due to 0
                    if (bill != null)
                    {
                        bill.AmountDue = 0m;
                        bill.BillStatus = "Paid";
                    }



                    var link = await _db.UserBills
                        .SingleOrDefaultAsync(ub => ub.UserId == payment.UserId && ub.BillId == payment.BillId);
                    if (link != null)
                        _db.UserBills.Remove(link);

                    TempData["Success"] = "PayPal payment completed.";
                }
                else
                {
                    payment.PaymentStatus = status; 
                    TempData["Info"] = $"PayPal returned status: {status}";
                }

                payment.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                if (payment != null)
                {
                    payment.PaymentStatus = "Failed";
                    payment.UpdatedAt = DateTime.UtcNow;
                    await _db.SaveChangesAsync();
                }
                TempData["Error"] = $"PayPal capture error: {ex.Message}";
            }

            return RedirectToAction("MyBills", "Bill");

        }


        [Authorize]

        public async Task<IActionResult> PayPalCancel(int paymentId)
        {
            var payment = await _db.Payment.FindAsync(paymentId);
            if (payment == null)
            {
                TempData["Info"] = "Payment not found.";
                return RedirectToAction("MyBills", "Bill");
            }

            if (!string.Equals(payment.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(payment.PaymentStatus, "Completed", StringComparison.OrdinalIgnoreCase))
            {
                payment.PaymentStatus = "Cancelled";
                payment.PaymentDate = DateTime.UtcNow;
                payment.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
            }

            TempData["Info"] = "Payment cancelled.";
            return RedirectToAction("MyBills", "Bill");
        }


        [Authorize]

        public async Task<IActionResult> StripeCancel(int paymentId)
        {
            var payment = await _db.Payment.FindAsync(paymentId);
            if (payment == null)
            {
                TempData["Error"] = "Payment not found.";
                return RedirectToAction("MyBills", "Bill");
            }

            bool stripeCancelled = false;
            try
            {
                var service = new Stripe.PaymentIntentService();
             
                if (!string.IsNullOrWhiteSpace(payment.ExternalPaymentId))
                {
                    var intent = await service.GetAsync(payment.ExternalPaymentId);
                    if (intent.Status != "succeeded" && intent.Status != "canceled")
                    {
                        var cancelledIntent = await service.CancelAsync(payment.ExternalPaymentId);
                        stripeCancelled = cancelledIntent.Status == "canceled";
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Stripe cancel attempt: {ex.Message}";
            }

            payment.PaymentStatus = "Cancelled";
            payment.PaymentDate = DateTime.UtcNow;
            payment.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            TempData["Success"] = stripeCancelled
                ? "Stripe payment cancelled."
                : "Payment marked cancelled.";

            return RedirectToAction("MyBills", "Bill");
        }

        [Authorize(Roles = "User, Tester")]
        public async Task<IActionResult> History()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var payments = await _db.Payment
                .Include(p => p.Bill)
                .ThenInclude(b => b.Biller)
                .Where(p => p.UserId == userId && (p.PaymentStatus == "Paid" || p.PaymentStatus == "Completed" || p.PaymentStatus == "Cancelled")).OrderByDescending(p => p.PaymentDate)
                .ToListAsync();

            return View("History", payments); 
        }
    }
}