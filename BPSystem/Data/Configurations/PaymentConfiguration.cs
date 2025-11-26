using BPSystem.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BPSystem.Data.Configurations
{
    public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
    {
        public void Configure(EntityTypeBuilder<Payment> builder)
        {
            builder.Property(p => p.Provider)
                   .HasConversion<int>()
                   .HasDefaultValue(PaymentProvider.Stripe);

            builder.Property(p => p.Currency)
                   .HasMaxLength(10)
                   .HasDefaultValue("NZD");

            builder.Property(p => p.ExternalPaymentId)
                   .HasMaxLength(200);

            builder.Property(p => p.CreatedAt)
                   .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(p => p.AmountPaid)
                   .HasColumnType("decimal(18,2)");

            builder.HasIndex(p => p.ExternalPaymentId);
            builder.HasIndex(p => new { p.UserId, p.BillId });
        }
    }
}