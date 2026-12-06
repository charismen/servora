using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Servora.Api.Features.Shops;
using Servora.Api.Infrastructure.Data.Interceptors;

namespace Servora.Api.Features.Finance;

public enum TaxRateScope
{
    Sales,
    Purchase,
    Both
}

public enum TaxCalculationMode
{
    Exclusive,
    Inclusive
}

public class TaxRate : IAuditableEntity
{
    public int Id { get; set; }
    public int ShopId { get; set; }
    public Shop Shop { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public decimal RatePercent { get; set; }
    public TaxRateScope TaxType { get; set; } = TaxRateScope.Both;
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}

public class TaxRateConfiguration : IEntityTypeConfiguration<TaxRate>
{
    public void Configure(EntityTypeBuilder<TaxRate> builder)
    {
        builder.ToTable("tax_rates");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(t => t.ShopId).HasColumnName("workspace_id");
        builder.Property(t => t.Name).HasColumnName("name").IsRequired().HasMaxLength(80);
        builder.Property(t => t.Code).HasColumnName("code").HasMaxLength(30);
        builder.Property(t => t.RatePercent).HasColumnName("rate_percent").HasPrecision(9, 4);
        builder.Property(t => t.TaxType).HasColumnName("tax_type").HasConversion<string>().IsRequired().HasMaxLength(20);
        builder.Property(t => t.IsDefault).HasColumnName("is_default").HasDefaultValue(false);
        builder.Property(t => t.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(t => t.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
        builder.Property(t => t.CreatedAt).HasColumnName("created_at");
        builder.Property(t => t.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(t => new { t.ShopId, t.Name }).IsUnique();
        builder.HasIndex(t => new { t.ShopId, t.IsActive, t.SortOrder });

        builder.HasOne(t => t.Shop)
            .WithMany()
            .HasForeignKey(t => t.ShopId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
