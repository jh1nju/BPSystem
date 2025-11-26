using System;
using System.Collections.Generic;

namespace BPSystem.Models;

public partial class Biller
{
    public int BillerId { get; set; }

    public string BillerName { get; set; }

    public string ServiceType { get; set; }

    public string ContactEmail { get; set; }

    public virtual ICollection<Bill> Bill { get; set; } = new List<Bill>();
}