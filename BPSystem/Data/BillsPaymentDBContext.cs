using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using BPSystem.Data.Configurations;
using BPSystem.Models;
using BPSystem.ViewModels;

namespace BPSystem.Data;

public partial class BillsPaymentDBContext : IdentityDbContext<AppUser, IdentityRole, string>
{
    public BillsPaymentDBContext(DbContextOptions<BillsPaymentDBContext> options)
        : base(options)
    {
    }

    public DbSet<NetworkBillsReportViewModel> networkBillsReportViewModel { get; set; }

    public DbSet<AppUser> AppUsers { get; set; }

    public virtual DbSet<Bill> Bill { get; set; }

    public virtual DbSet<Biller> Biller { get; set; }

    public DbSet<UserBill> UserBills { get; set; }

    public virtual DbSet<Payment> Payment { get; set; }

    public virtual DbSet<PaymentMethod> PaymentMethod { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);


        modelBuilder.Entity<Bill>(entity =>
        {
            entity.Property(e => e.AccountNumber).HasMaxLength(50);
            entity.Property(e => e.AmountDue).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Biller).WithMany(p => p.Bill).HasForeignKey(d => d.BillerId);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.Property(e => e.AmountPaid).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Bill).WithMany(p => p.Payment).HasForeignKey(d => d.BillId);
        });

        modelBuilder.Entity<PaymentMethod>(entity =>
        {
            entity.HasKey(e => e.MethodId);

            entity.Property(e => e.UserId).HasMaxLength(450);
        });

        modelBuilder.Entity<UserBill>().HasKey(ub => new { ub.UserId, ub.BillId });

        // relationship definitions
        modelBuilder.Entity<UserBill>()
            .HasOne(ub => ub.User)
            .WithMany(u => u.UserBills)
            .HasForeignKey(ub => ub.UserId);

        modelBuilder.Entity<UserBill>()
            .HasOne(ub => ub.Bill)
            .WithMany()
            .HasForeignKey(ub => ub.BillId);

        modelBuilder.ApplyConfiguration(new PaymentConfiguration());


        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}