using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Servora.Api.Features.Assets;
using Servora.Api.Features.Customers;
using Servora.Api.Features.Identity.Users;
using Servora.Api.Features.ServiceTickets;
using Servora.Api.Features.Shops;
using Servora.Api.Infrastructure.Data.Interceptors;

namespace Servora.Api.Features.Finance;

public class FinancialTransaction : IAuditableEntity
{
    public int Id { get; set; }
    public int ShopId { get; set; }
    public Shop Shop { get; set; } = null!;
    public string TransactionNumber { get; set; } = string.Empty;
    public FinancialTransactionType Type { get; set; }
    public FinancialDirection Direction { get; set; }
    public int PocketId { get; set; }
    public FinancialPocket Pocket { get; set; } = null!;
    public decimal SubtotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal ShippingAmount { get; set; }
    public int? TaxRateId { get; set; }
    public TaxRate? TaxRate { get; set; }
    public string? TaxRateNameSnapshot { get; set; }
    public decimal TaxRatePercent { get; set; }
    public TaxCalculationMode TaxCalculationMode { get; set; } = TaxCalculationMode.Exclusive;
    public decimal TaxAmount { get; set; }
    public decimal NetAmount { get; set; }
    public decimal Amount { get; set; }
    public DateTimeOffset TransactionDate { get; set; } = DateTimeOffset.UtcNow;
    public string? ReferenceNumber { get; set; }
    public string? CounterpartyName { get; set; }
    public string? Notes { get; set; }

    public int? ServiceTicketId { get; set; }
    public ServiceTicket? ServiceTicket { get; set; }
    public int? PaymentRecordId { get; set; }
    public PaymentRecord? PaymentRecord { get; set; }
    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public int? CostCategoryId { get; set; }
    public CostCategory? CostCategory { get; set; }
    public int? AssetId { get; set; }
    public Asset? Asset { get; set; }
    public int? PayrollPayoutId { get; set; }
    public PayrollPayout? PayrollPayout { get; set; }
    public string? TransferGroupKey { get; set; }

    public int? CreatedByUserId { get; set; }
    public ApplicationUser? CreatedByUser { get; set; }
    public bool IsVoided { get; set; }
    public DateTimeOffset? VoidedAt { get; set; }
    public int? VoidedByUserId { get; set; }
    public ApplicationUser? VoidedByUser { get; set; }
    public string? VoidReason { get; set; }

    public bool IsReconciled { get; set; }
    public DateTimeOffset? ReconciledAt { get; set; }
    public int? ReconciledByUserId { get; set; }
    public ApplicationUser? ReconciledByUser { get; set; }
    public string? ExternalReference { get; set; }
    public int? DistributionRunId { get; set; }
    public FinancialDistributionRun? DistributionRun { get; set; }
    public int? DistributionOwnerId { get; set; }
    public ProfitDistributionOwner? DistributionOwner { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    public ICollection<FinancialTransactionItem> Items { get; set; } = new List<FinancialTransactionItem>();
}

public enum FinancialTransactionType
{
    TicketSale,
    StandaloneSale,
    TicketRefund,
    SaleRefund,
    Purchase,
    Cost,
    Payroll,
    TransferOut,
    TransferIn,
    OwnerDraw,
    CapitalInjection,
    DistributionAllocation
}

public enum FinancialDirection
{
    In,
    Out
}

public class FinancialTransactionConfiguration : IEntityTypeConfiguration<FinancialTransaction>
{
    public void Configure(EntityTypeBuilder<FinancialTransaction> builder)
    {
        builder.ToTable("financial_transactions");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(t => t.ShopId).HasColumnName("workspace_id");
        builder.Property(t => t.TransactionNumber).HasColumnName("transaction_number").IsRequired().HasMaxLength(60);
        builder.Property(t => t.Type).HasColumnName("type").HasConversion<string>().IsRequired().HasMaxLength(30);
        builder.Property(t => t.Direction).HasColumnName("direction").HasConversion<string>().IsRequired().HasMaxLength(10);
        builder.Property(t => t.PocketId).HasColumnName("pocket_id");
        builder.Property(t => t.SubtotalAmount).HasColumnName("subtotal_amount").HasPrecision(18, 2);
        builder.Property(t => t.DiscountAmount).HasColumnName("discount_amount").HasPrecision(18, 2);
        builder.Property(t => t.ShippingAmount).HasColumnName("shipping_amount").HasPrecision(18, 2);
        builder.Property(t => t.TaxRateId).HasColumnName("tax_rate_id");
        builder.Property(t => t.TaxRateNameSnapshot).HasColumnName("tax_rate_name_snapshot").HasMaxLength(80);
        builder.Property(t => t.TaxRatePercent).HasColumnName("tax_rate_percent").HasPrecision(9, 4);
        builder.Property(t => t.TaxCalculationMode).HasColumnName("tax_calculation_mode").HasConversion<string>().IsRequired().HasMaxLength(20).HasDefaultValue(TaxCalculationMode.Exclusive);
        builder.Property(t => t.TaxAmount).HasColumnName("tax_amount").HasPrecision(18, 2);
        builder.Property(t => t.NetAmount).HasColumnName("net_amount").HasPrecision(18, 2);
        builder.Property(t => t.Amount).HasColumnName("amount").HasPrecision(18, 2);
        builder.Property(t => t.TransactionDate).HasColumnName("transaction_date");
        builder.Property(t => t.ReferenceNumber).HasColumnName("reference_number").HasMaxLength(120);
        builder.Property(t => t.CounterpartyName).HasColumnName("counterparty_name").HasMaxLength(180);
        builder.Property(t => t.Notes).HasColumnName("notes").HasMaxLength(1000);

        builder.Property(t => t.ServiceTicketId).HasColumnName("service_ticket_id");
        builder.Property(t => t.PaymentRecordId).HasColumnName("payment_record_id");
        builder.Property(t => t.CustomerId).HasColumnName("customer_id");
        builder.Property(t => t.CostCategoryId).HasColumnName("cost_category_id");
        builder.Property(t => t.AssetId).HasColumnName("asset_id");
        builder.Property(t => t.PayrollPayoutId).HasColumnName("payroll_payout_id");
        builder.Property(t => t.TransferGroupKey).HasColumnName("transfer_group_key").HasMaxLength(64);

        builder.Property(t => t.CreatedByUserId).HasColumnName("created_by_user_id");
        builder.Property(t => t.IsVoided).HasColumnName("is_voided").HasDefaultValue(false);
        builder.Property(t => t.VoidedAt).HasColumnName("voided_at");
        builder.Property(t => t.VoidedByUserId).HasColumnName("voided_by_user_id");
        builder.Property(t => t.VoidReason).HasColumnName("void_reason").HasMaxLength(500);
        builder.Property(t => t.IsReconciled).HasColumnName("is_reconciled").HasDefaultValue(false);
        builder.Property(t => t.ReconciledAt).HasColumnName("reconciled_at");
        builder.Property(t => t.ReconciledByUserId).HasColumnName("reconciled_by_user_id");
        builder.Property(t => t.ExternalReference).HasColumnName("external_reference").HasMaxLength(120);
        builder.Property(t => t.DistributionRunId).HasColumnName("distribution_run_id");
        builder.Property(t => t.DistributionOwnerId).HasColumnName("distribution_owner_id");
        builder.Property(t => t.CreatedAt).HasColumnName("created_at");
        builder.Property(t => t.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(t => new { t.ShopId, t.TransactionNumber }).IsUnique();
        builder.HasIndex(t => new { t.ShopId, t.TransactionDate, t.IsVoided });
        builder.HasIndex(t => new { t.ShopId, t.PocketId, t.IsVoided, t.TransactionDate });
        builder.HasIndex(t => new { t.ShopId, t.Type, t.TransactionDate });
        builder.HasIndex(t => new { t.ShopId, t.PaymentRecordId });
        builder.HasIndex(t => new { t.ShopId, t.TransferGroupKey });
        builder.HasIndex(t => new { t.ShopId, t.IsReconciled, t.TransactionDate });
        builder.HasIndex(t => new { t.ShopId, t.DistributionRunId });

        builder.HasOne(t => t.Shop)
            .WithMany()
            .HasForeignKey(t => t.ShopId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(t => t.Pocket)
            .WithMany()
            .HasForeignKey(t => t.PocketId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.TaxRate)
            .WithMany()
            .HasForeignKey(t => t.TaxRateId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(t => t.ServiceTicket)
            .WithMany()
            .HasForeignKey(t => t.ServiceTicketId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(t => t.PaymentRecord)
            .WithMany()
            .HasForeignKey(t => t.PaymentRecordId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(t => t.Customer)
            .WithMany()
            .HasForeignKey(t => t.CustomerId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(t => t.CostCategory)
            .WithMany()
            .HasForeignKey(t => t.CostCategoryId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(t => t.Asset)
            .WithMany()
            .HasForeignKey(t => t.AssetId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(t => t.PayrollPayout)
            .WithMany()
            .HasForeignKey(t => t.PayrollPayoutId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(t => t.CreatedByUser)
            .WithMany()
            .HasForeignKey(t => t.CreatedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(t => t.VoidedByUser)
            .WithMany()
            .HasForeignKey(t => t.VoidedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(t => t.ReconciledByUser)
            .WithMany()
            .HasForeignKey(t => t.ReconciledByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(t => t.DistributionRun)
            .WithMany()
            .HasForeignKey(t => t.DistributionRunId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(t => t.DistributionOwner)
            .WithMany()
            .HasForeignKey(t => t.DistributionOwnerId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
