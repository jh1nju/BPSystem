using System;
using System.Collections.Generic;

namespace BPSystem.Models;

public partial class Payment
{
    public int PaymentId { get; set; }

    public int BillId { get; set; }
    public string UserId { get; set; }
    public AppUser User { get; set; }

    public string MethodOfPayment { get; set; }

    public decimal AmountPaid { get; set; }

    public DateTime? PaymentDate { get; set; }

    public string TransactionReference { get; set; }

    public string PaymentStatus { get; set; }

    public virtual Bill Bill { get; set; }
    public PaymentProvider Provider { get; internal set; }

    public string Currency { get; set; }
    public DateTime CreatedAt { get; internal set; }
    public string ExternalPaymentId { get; internal set; }
    public DateTime UpdatedAt { get; internal set; }
}