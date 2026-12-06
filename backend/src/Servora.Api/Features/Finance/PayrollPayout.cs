using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Servora.Api.Features.Identity.Users;
using Servora.Api.Features.Shops;
using Servora.Api.Infrastructure.Data.Interceptors;

namespace Servora.Api.Features.Finance;

public class PayrollPayout : IAuditableEntity
{
    public int Id { get; set; }
    public int ShopId { get; set; }
    public Shop Shop { get; set; } = null!;
    public int ShopUserId { get; set; }
    public ShopUser ShopUser { get; set; } = null!;
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public decimal Amount { get; set; }
    public int PocketId { get; set; }
    public FinancialPocket Pocket { get; set; } = null!;
    public DateTimeOffset PaidAt { get; set; } = DateTimeOffset.UtcNow;
    public string? Notes { get; set; }
    public int CreatedByUserId { get; set; }
    public ApplicationUser CreatedByUser { get; set; } = null!;
    public bool IsVoided { get; set; }
    public DateTimeOffset? VoidedAt { get; set; }
    public int? VoidedByUserId { get; set; }
    public ApplicationUser? VoidedByUser { get; set; }
    public string? VoidReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}

public class PayrollPayoutConfiguration : IEntityTypeConfiguration<PayrollPayout>
{
    public void Configure(EntityTypeBuilder<PayrollPayout> builder)
    {
        builder.ToTable("payroll_payouts");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(p => p.ShopId).HasColumnName("workspace_id");
        builder.Property(p => p.ShopUserId).HasColumnName("workspace_user_id");
        builder.Property(p => p.PeriodStart).HasColumnName("period_start");
        builder.Property(p => p.PeriodEnd).HasColumnName("period_end");
        builder.Property(p => p.Amount).HasColumnName("amount").HasPrecision(18, 2);
        builder.Property(p => p.PocketId).HasColumnName("pocket_id");
        builder.Property(p => p.PaidAt).HasColumnName("paid_at");
        builder.Property(p => p.Notes).HasColumnName("notes").HasMaxLength(500);
        builder.Property(p => p.CreatedByUserId).HasColumnName("created_by_user_id");
        builder.Property(p => p.IsVoided).HasColumnName("is_voided").HasDefaultValue(false);
        builder.Property(p => p.VoidedAt).HasColumnName("voided_at");
        builder.Property(p => p.VoidedByUserId).HasColumnName("voided_by_user_id");
        builder.Property(p => p.VoidReason).HasColumnName("void_reason").HasMaxLength(500);
        builder.Property(p => p.CreatedAt).HasColumnName("created_at");
        builder.Property(p => p.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(p => new { p.ShopId, p.ShopUserId, p.PeriodStart, p.PeriodEnd, p.IsVoided });
        builder.HasIndex(p => new { p.ShopId, p.PaidAt, p.IsVoided });

        builder.HasOne(p => p.Shop)
            .WithMany()
            .HasForeignKey(p => p.ShopId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(p => p.ShopUser)
            .WithMany()
            .HasForeignKey(p => p.ShopUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Pocket)
            .WithMany()
            .HasForeignKey(p => p.PocketId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.CreatedByUser)
            .WithMany()
            .HasForeignKey(p => p.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.VoidedByUser)
            .WithMany()
            .HasForeignKey(p => p.VoidedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
