using System;
using System.ComponentModel.DataAnnotations;

namespace BPSystem.Models;


public partial class PaymentMethod
{
    public int MethodId { get; set; }

    [Required]
    [MaxLength(450)]
    public string UserId { get; set; }
    public AppUser User { get; set; }

   
    public PaymentProvider Provider { get; set; }

    [Required]
    [MaxLength(400)]
    public string ProviderToken { get; set; }

    [Required]
    [MaxLength(200)]
    public string DisplayName { get; set; }

    [MaxLength(4)]
    public string Last4 { get; set; }

    [MaxLength(50)]
    public string CardBrand { get; set; }

    public int? ExpMonth { get; set; }
    public int? ExpYear { get; set; }

    [MaxLength(200)]
    public string PayPalPayerId { get; set; }

    [MaxLength(200)]
    public string PayPalEmail { get; set; }

    public bool? IsDefault { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string Notes { get; set; }
}