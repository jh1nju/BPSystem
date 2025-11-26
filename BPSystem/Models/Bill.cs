using System;
using System.Collections.Generic;

namespace BPSystem.Models;

public partial class Bill
{
    public int BillId { get; set; }

    public int BillerId { get; set; }

    public decimal AmountDue { get; set; }

    public DateOnly DueDate { get; set; }

    public string BillStatus { get; set; }

    public string AccountNumber { get; set; }

    public virtual Biller Biller { get; set; }

    public virtual ICollection<Payment> Payment { get; set; } = new List<Payment>();
}