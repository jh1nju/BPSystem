using System.Text.Json;
using BPSystem.Services.Payment;
using BPSystem.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BPSystem.Controllers
{
    [Route("api/paypal")]
    [ApiController]
    public class PayPalController : ControllerBase
    {
        private readonly PayPalClient _paypal;
        private readonly BillsPaymentDBContext _db;

        public PayPalController(PayPalClient paypal, BillsPaymentDBContext db)
        {
            _paypal = paypal;
            _db = db;
        }

        // POST: /api/paypal/create-order
        [HttpPost("create-order")]
        public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest req)
        {
            if (req == null || req.BillId <= 0) return BadRequest();

            var bill = await _db.Bill.AsNoTracking().FirstOrDefaultAsync(b => b.BillId == req.BillId);
            if (bill == null) return NotFound();

            var doc = await _paypal.CreateOrderAsync(amount: bill.AmountDue);
            var id = doc.RootElement.GetProperty("id").GetString();
            return Ok(new { id });
        }

        // POST: /api/paypal/capture-order/{orderId}
        [HttpPost("capture-order/{orderId}")]
        public async Task<IActionResult> CaptureOrder([FromRoute] string orderId)
        {
            var doc = await _paypal.CaptureOrderAsync(orderId);
            return Ok(JsonDocument.Parse(doc.RootElement.GetRawText()).RootElement);
        }

        public class CreateOrderRequest
        {
            public int BillId { get; set; }
        }
    }
}