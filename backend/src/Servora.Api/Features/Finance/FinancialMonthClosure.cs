using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Servora.Api.Features.Identity.Users;
using Servora.Api.Features.Shops;
using Servora.Api.Infrastructure.Data.Interceptors;

namespace Servora.Api.Features.Finance;

public class FinancialMonthClosure : IAuditableEntity
{
    public int Id { get; set; }
    public int ShopId { get; set; }
    public Shop Shop { get; set; } = null!;
    public int Year { get; set; }
    public int Month { get; set; }
    public MonthClosureStatus Status { get; set; } = MonthClosureStatus.Closed;
    public decimal OpeningTotalBalance { get; set; }
    public decimal TotalInflows { get; set; }
    public decimal TotalOutflows { get; set; }
    public decimal ClosingTotalBalance { get; set; }
    public string SnapshotJson { get; set; } = "{}";
    public string? Notes { get; set; }
    public int ClosedByUserId { get; set; }
    public ApplicationUser ClosedByUser { get; set; } = null!;
    public DateTimeOffset ClosedAt { get; set; } = DateTimeOffset.UtcNow;
    public int? ReopenedByUserId { get; set; }
    public ApplicationUser? ReopenedByUser { get; set; }
    public DateTimeOffset? ReopenedAt { get; set; }
    public string? ReopenReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}

public enum MonthClosureStatus
{
    Closed,
    Reopened
}

public class FinancialMonthClosureConfiguration : IEntityTypeConfiguration<FinancialMonthClosure>
{
    public void Configure(EntityTypeBuilder<FinancialMonthClosure> builder)
    {
        builder.ToTable("financial_month_closures");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(c => c.ShopId).HasColumnName("workspace_id");
        builder.Property(c => c.Year).HasColumnName("year");
        builder.Property(c => c.Month).HasColumnName("month");
        builder.Property(c => c.Status).HasColumnName("status").HasConversion<string>().IsRequired().HasMaxLength(20);
        builder.Property(c => c.OpeningTotalBalance).HasColumnName("opening_total_balance").HasPrecision(18, 2);
        builder.Property(c => c.TotalInflows).HasColumnName("total_inflows").HasPrecision(18, 2);
        builder.Property(c => c.TotalOutflows).HasColumnName("total_outflows").HasPrecision(18, 2);
        builder.Property(c => c.ClosingTotalBalance).HasColumnName("closing_total_balance").HasPrecision(18, 2);
        builder.Property(c => c.SnapshotJson).HasColumnName("snapshot_json").IsRequired();
        builder.Property(c => c.Notes).HasColumnName("notes").HasMaxLength(500);
        builder.Property(c => c.ClosedByUserId).HasColumnName("closed_by_user_id");
        builder.Property(c => c.ClosedAt).HasColumnName("closed_at");
        builder.Property(c => c.ReopenedByUserId).HasColumnName("reopened_by_user_id");
        builder.Property(c => c.ReopenedAt).HasColumnName("reopened_at");
        builder.Property(c => c.ReopenReason).HasColumnName("reopen_reason").HasMaxLength(500);
        builder.Property(c => c.CreatedAt).HasColumnName("created_at");
        builder.Property(c => c.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(c => new { c.ShopId, c.Year, c.Month }).IsUnique();

        builder.HasOne(c => c.Shop)
            .WithMany()
            .HasForeignKey(c => c.ShopId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(c => c.ClosedByUser)
            .WithMany()
            .HasForeignKey(c => c.ClosedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.ReopenedByUser)
            .WithMany()
            .HasForeignKey(c => c.ReopenedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
