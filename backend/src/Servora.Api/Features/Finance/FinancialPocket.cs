using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Servora.Api.Features.Shops;
using Servora.Api.Infrastructure.Data.Interceptors;

namespace Servora.Api.Features.Finance;

public class FinancialPocket : IAuditableEntity
{
    public int Id { get; set; }
    public int ShopId { get; set; }
    public Shop Shop { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public PocketType PocketType { get; set; } = PocketType.Cash;
    public bool AllowForSalesPayments { get; set; } = true;
    public decimal OpeningBalance { get; set; }
    public string? AccountGroup { get; set; }
    public bool IsOperationalFloat { get; set; }
    public decimal? TargetFloatBalance { get; set; }
    public int? DefaultSettlementPocketId { get; set; }
    public FinancialPocket? DefaultSettlementPocket { get; set; }
    public decimal? DefaultFeePercent { get; set; }
    public decimal? DefaultFixedFee { get; set; }
    public string? Notes { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? ArchivedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}

public enum PocketType
{
    Cash,
    Bank,
    DigitalWallet,
    Savings,
    Other
}

public class FinancialPocketConfiguration : IEntityTypeConfiguration<FinancialPocket>
{
    public void Configure(EntityTypeBuilder<FinancialPocket> builder)
    {
        builder.ToTable("financial_pockets");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(p => p.ShopId).HasColumnName("workspace_id");
        builder.Property(p => p.Name).HasColumnName("name").IsRequired().HasMaxLength(120);
        builder.Property(p => p.PocketType).HasColumnName("pocket_type").HasConversion<string>().IsRequired().HasMaxLength(30);
        builder.Property(p => p.AllowForSalesPayments).HasColumnName("allow_for_sales_payments").HasDefaultValue(true);
        builder.Property(p => p.OpeningBalance).HasColumnName("opening_balance").HasPrecision(18, 2);
        builder.Property(p => p.AccountGroup).HasColumnName("account_group").HasMaxLength(80);
        builder.Property(p => p.IsOperationalFloat).HasColumnName("is_operational_float").HasDefaultValue(false);
        builder.Property(p => p.TargetFloatBalance).HasColumnName("target_float_balance").HasPrecision(18, 2);
        builder.Property(p => p.DefaultSettlementPocketId).HasColumnName("default_settlement_pocket_id");
        builder.Property(p => p.DefaultFeePercent).HasColumnName("default_fee_percent").HasPrecision(7, 4);
        builder.Property(p => p.DefaultFixedFee).HasColumnName("default_fixed_fee").HasPrecision(18, 2);
        builder.Property(p => p.Notes).HasColumnName("notes").HasMaxLength(500);
        builder.Property(p => p.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
        builder.Property(p => p.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(p => p.ArchivedAt).HasColumnName("archived_at");
        builder.Property(p => p.CreatedAt).HasColumnName("created_at");
        builder.Property(p => p.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(p => new { p.ShopId, p.Name }).IsUnique();
        builder.HasIndex(p => new { p.ShopId, p.IsActive, p.SortOrder });
        builder.HasIndex(p => new { p.ShopId, p.AccountGroup });

        builder.HasOne(p => p.Shop)
            .WithMany()
            .HasForeignKey(p => p.ShopId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(p => p.DefaultSettlementPocket)
            .WithMany()
            .HasForeignKey(p => p.DefaultSettlementPocketId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
