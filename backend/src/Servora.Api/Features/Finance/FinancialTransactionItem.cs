using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Servora.Api.Features.Inventory;
using Servora.Api.Features.Shops;

namespace Servora.Api.Features.Finance;

public class FinancialTransactionItem
{
    public int Id { get; set; }
    public int ShopId { get; set; }
    public Shop Shop { get; set; } = null!;
    public int FinancialTransactionId { get; set; }
    public FinancialTransaction FinancialTransaction { get; set; } = null!;
    public int? InventoryItemId { get; set; }
    public InventoryItem? InventoryItem { get; set; }
    public int? InventoryMovementId { get; set; }
    public InventoryMovement? InventoryMovement { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1m;
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
    public decimal? CostPriceSnapshot { get; set; }
    public bool IsTaxExempt { get; set; }
    public decimal TaxAmount { get; set; }
}

public class FinancialTransactionItemConfiguration : IEntityTypeConfiguration<FinancialTransactionItem>
{
    public void Configure(EntityTypeBuilder<FinancialTransactionItem> builder)
    {
        builder.ToTable("financial_transaction_items");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(i => i.ShopId).HasColumnName("workspace_id");
        builder.Property(i => i.FinancialTransactionId).HasColumnName("financial_transaction_id");
        builder.Property(i => i.InventoryItemId).HasColumnName("inventory_item_id");
        builder.Property(i => i.InventoryMovementId).HasColumnName("inventory_movement_id");
        builder.Property(i => i.Description).HasColumnName("description").IsRequired().HasMaxLength(250);
        builder.Property(i => i.Quantity).HasColumnName("quantity").HasPrecision(18, 2);
        builder.Property(i => i.UnitPrice).HasColumnName("unit_price").HasPrecision(18, 2);
        builder.Property(i => i.LineTotal).HasColumnName("line_total").HasPrecision(18, 2);
        builder.Property(i => i.CostPriceSnapshot).HasColumnName("cost_price_snapshot").HasPrecision(18, 2);
        builder.Property(i => i.IsTaxExempt).HasColumnName("is_tax_exempt").HasDefaultValue(false);
        builder.Property(i => i.TaxAmount).HasColumnName("tax_amount").HasPrecision(18, 2);

        builder.HasIndex(i => new { i.ShopId, i.FinancialTransactionId });
        builder.HasIndex(i => new { i.ShopId, i.InventoryItemId });

        builder.HasOne(i => i.Shop)
            .WithMany()
            .HasForeignKey(i => i.ShopId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(i => i.FinancialTransaction)
            .WithMany(t => t.Items)
            .HasForeignKey(i => i.FinancialTransactionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(i => i.InventoryItem)
            .WithMany()
            .HasForeignKey(i => i.InventoryItemId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(i => i.InventoryMovement)
            .WithMany()
            .HasForeignKey(i => i.InventoryMovementId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
