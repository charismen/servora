using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Servora.Api.Features.Identity.Users;
using Servora.Api.Features.Shops;
using Servora.Api.Infrastructure.Data.Interceptors;

namespace Servora.Api.Features.Finance;

public enum DistributionBaseMode
{
    CashBasis,
    AccrualOperatingProfit,
    ManualBase
}

public enum DistributionRuleType
{
    PercentageOfBase,
    FixedAmount,
    PerHeadcount,
    OperationalFloatReplenishment
}

public enum DistributionActionType
{
    TransferToPocket,
    AllocationExpense
}

public enum DistributionHeadcountSource
{
    ActiveShopUsers,
    ActiveNonOwnerStaff,
    ManualCount
}

public enum DistributionRoundingMode
{
    None,
    RoundUp,
    RoundDown,
    RoundNearest
}

public enum DistributionRunStatus
{
    Draft,
    Executed,
    Voided
}

public enum DistributionLineKind
{
    PercentageAllocation,
    FixedSavings,
    PerHeadcountSavings,
    FloatReplenishment,
    PayrollDeduction,
    PayrollRoundingSweep,
    OwnerShare,
    RemainderSweep,
    CapitalReinvestment
}

public class ProfitDistributionConfig : IAuditableEntity
{
    public int Id { get; set; }
    public int ShopId { get; set; }
    public Shop Shop { get; set; } = null!;
    public DistributionBaseMode BaseMode { get; set; } = DistributionBaseMode.CashBasis;
    public int? DefaultSourcePocketId { get; set; }
    public FinancialPocket? DefaultSourcePocket { get; set; }
    public int? RemainderTargetPocketId { get; set; }
    public FinancialPocket? RemainderTargetPocket { get; set; }
    public DistributionRoundingMode DefaultOwnerRoundingMode { get; set; } = DistributionRoundingMode.RoundDown;
    public decimal DefaultOwnerRoundingUnit { get; set; } = 1000m;
    public bool IncludePendingPayroll { get; set; } = true;
    public bool WarnCashExceedsAccrual { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}

public class ProfitDistributionRule : IAuditableEntity
{
    public int Id { get; set; }
    public int ShopId { get; set; }
    public Shop Shop { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public DistributionRuleType RuleType { get; set; } = DistributionRuleType.FixedAmount;
    public DistributionActionType ActionType { get; set; } = DistributionActionType.TransferToPocket;
    public decimal? Percentage { get; set; }
    public decimal? FixedAmount { get; set; }
    public DistributionHeadcountSource HeadcountSource { get; set; } = DistributionHeadcountSource.ActiveShopUsers;
    public int? ManualHeadcount { get; set; }
    public int? DefaultSourcePocketId { get; set; }
    public FinancialPocket? DefaultSourcePocket { get; set; }
    public int? TargetPocketId { get; set; }
    public FinancialPocket? TargetPocket { get; set; }
    public int? CostCategoryId { get; set; }
    public CostCategory? CostCategory { get; set; }
    public DistributionRoundingMode RoundingMode { get; set; } = DistributionRoundingMode.None;
    public decimal RoundingUnit { get; set; } = 1m;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}

public class ProfitDistributionOwner : IAuditableEntity
{
    public int Id { get; set; }
    public int ShopId { get; set; }
    public Shop Shop { get; set; } = null!;
    public string DisplayName { get; set; } = string.Empty;
    public int? ShopUserId { get; set; }
    public ShopUser? ShopUser { get; set; }
    public decimal SharePercent { get; set; }
    public int? DefaultSourcePocketId { get; set; }
    public FinancialPocket? DefaultSourcePocket { get; set; }
    public DistributionRoundingMode RoundingMode { get; set; } = DistributionRoundingMode.RoundDown;
    public decimal RoundingUnit { get; set; } = 1000m;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}

public class FinancialDistributionRun : IAuditableEntity
{
    public int Id { get; set; }
    public int ShopId { get; set; }
    public Shop Shop { get; set; } = null!;
    public int Year { get; set; }
    public int Month { get; set; }
    public DistributionRunStatus Status { get; set; } = DistributionRunStatus.Draft;
    public DistributionBaseMode BaseMode { get; set; } = DistributionBaseMode.CashBasis;
    public decimal? ManualDistributableBaseAmount { get; set; }
    public decimal DistributableBaseAmount { get; set; }
    public decimal AccrualProfitReference { get; set; }
    public decimal TotalAllocations { get; set; }
    public decimal TotalSavingsTransfers { get; set; }
    public decimal TotalFloatReplenishment { get; set; }
    public decimal StaffPayrollPaid { get; set; }
    public decimal StaffPayrollPending { get; set; }
    public decimal PayrollRoundingSweep { get; set; }
    public decimal OwnerPoolAmount { get; set; }
    public decimal TotalOwnerDraws { get; set; }
    public decimal RoundingRemainderAmount { get; set; }
    public int? RemainderTargetPocketId { get; set; }
    public FinancialPocket? RemainderTargetPocket { get; set; }
    public decimal CapitalReinvestmentAmount { get; set; }
    public decimal UnallocatedFinalBalance { get; set; }
    public string? Notes { get; set; }
    public string SnapshotJson { get; set; } = "{}";
    public int? ExecutedByUserId { get; set; }
    public ApplicationUser? ExecutedByUser { get; set; }
    public DateTimeOffset? ExecutedAt { get; set; }
    public int? VoidedByUserId { get; set; }
    public ApplicationUser? VoidedByUser { get; set; }
    public DateTimeOffset? VoidedAt { get; set; }
    public string? VoidReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    public ICollection<FinancialDistributionRunLine> Lines { get; set; } = new List<FinancialDistributionRunLine>();
}

public class FinancialDistributionRunLine
{
    public int Id { get; set; }
    public int ShopId { get; set; }
    public Shop Shop { get; set; } = null!;
    public int DistributionRunId { get; set; }
    public FinancialDistributionRun DistributionRun { get; set; } = null!;
    public DistributionLineKind LineKind { get; set; }
    public int? SourceRuleId { get; set; }
    public ProfitDistributionRule? SourceRule { get; set; }
    public int? OwnerId { get; set; }
    public ProfitDistributionOwner? Owner { get; set; }
    public string Label { get; set; } = string.Empty;
    public decimal ComputedAmount { get; set; }
    public decimal RoundingAdjustment { get; set; }
    public decimal FinalAmount { get; set; }
    public bool IsOverridden { get; set; }
    public bool IsSkipped { get; set; }
    public int? SourcePocketId { get; set; }
    public FinancialPocket? SourcePocket { get; set; }
    public int? TargetPocketId { get; set; }
    public FinancialPocket? TargetPocket { get; set; }
    public int? CostCategoryId { get; set; }
    public CostCategory? CostCategory { get; set; }
    public int? GeneratedTransactionId { get; set; }
    public FinancialTransaction? GeneratedTransaction { get; set; }
    public string? TransferGroupKey { get; set; }
    public int SortOrder { get; set; }
    public string? Notes { get; set; }
}

public class ProfitDistributionConfigConfiguration : IEntityTypeConfiguration<ProfitDistributionConfig>
{
    public void Configure(EntityTypeBuilder<ProfitDistributionConfig> builder)
    {
        builder.ToTable("profit_distribution_configs");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(c => c.ShopId).HasColumnName("workspace_id");
        builder.Property(c => c.BaseMode).HasColumnName("base_mode").HasConversion<string>().IsRequired().HasMaxLength(30).HasDefaultValue(DistributionBaseMode.CashBasis);
        builder.Property(c => c.DefaultSourcePocketId).HasColumnName("default_source_pocket_id");
        builder.Property(c => c.RemainderTargetPocketId).HasColumnName("remainder_target_pocket_id");
        builder.Property(c => c.DefaultOwnerRoundingMode).HasColumnName("default_owner_rounding_mode").HasConversion<string>().IsRequired().HasMaxLength(20);
        builder.Property(c => c.DefaultOwnerRoundingUnit).HasColumnName("default_owner_rounding_unit").HasPrecision(18, 2).HasDefaultValue(1000m);
        builder.Property(c => c.IncludePendingPayroll).HasColumnName("include_pending_payroll").HasDefaultValue(true);
        builder.Property(c => c.WarnCashExceedsAccrual).HasColumnName("warn_cash_exceeds_accrual").HasDefaultValue(true);
        builder.Property(c => c.CreatedAt).HasColumnName("created_at");
        builder.Property(c => c.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(c => c.ShopId).IsUnique();

        builder.HasOne(c => c.Shop).WithMany().HasForeignKey(c => c.ShopId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(c => c.DefaultSourcePocket).WithMany().HasForeignKey(c => c.DefaultSourcePocketId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(c => c.RemainderTargetPocket).WithMany().HasForeignKey(c => c.RemainderTargetPocketId).OnDelete(DeleteBehavior.SetNull);
    }
}

public class ProfitDistributionRuleConfiguration : IEntityTypeConfiguration<ProfitDistributionRule>
{
    public void Configure(EntityTypeBuilder<ProfitDistributionRule> builder)
    {
        builder.ToTable("profit_distribution_rules");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(r => r.ShopId).HasColumnName("workspace_id");
        builder.Property(r => r.Name).HasColumnName("name").IsRequired().HasMaxLength(120);
        builder.Property(r => r.Code).HasColumnName("code").HasMaxLength(50);
        builder.Property(r => r.RuleType).HasColumnName("rule_type").HasConversion<string>().IsRequired().HasMaxLength(40);
        builder.Property(r => r.ActionType).HasColumnName("action_type").HasConversion<string>().IsRequired().HasMaxLength(30);
        builder.Property(r => r.Percentage).HasColumnName("percentage").HasPrecision(9, 4);
        builder.Property(r => r.FixedAmount).HasColumnName("fixed_amount").HasPrecision(18, 2);
        builder.Property(r => r.HeadcountSource).HasColumnName("headcount_source").HasConversion<string>().IsRequired().HasMaxLength(30);
        builder.Property(r => r.ManualHeadcount).HasColumnName("manual_headcount");
        builder.Property(r => r.DefaultSourcePocketId).HasColumnName("default_source_pocket_id");
        builder.Property(r => r.TargetPocketId).HasColumnName("target_pocket_id");
        builder.Property(r => r.CostCategoryId).HasColumnName("cost_category_id");
        builder.Property(r => r.RoundingMode).HasColumnName("rounding_mode").HasConversion<string>().IsRequired().HasMaxLength(20);
        builder.Property(r => r.RoundingUnit).HasColumnName("rounding_unit").HasPrecision(18, 2).HasDefaultValue(1m);
        builder.Property(r => r.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
        builder.Property(r => r.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(r => r.CreatedAt).HasColumnName("created_at");
        builder.Property(r => r.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(r => new { r.ShopId, r.Name }).IsUnique();
        builder.HasIndex(r => new { r.ShopId, r.IsActive, r.SortOrder });

        builder.HasOne(r => r.Shop).WithMany().HasForeignKey(r => r.ShopId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(r => r.DefaultSourcePocket).WithMany().HasForeignKey(r => r.DefaultSourcePocketId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(r => r.TargetPocket).WithMany().HasForeignKey(r => r.TargetPocketId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(r => r.CostCategory).WithMany().HasForeignKey(r => r.CostCategoryId).OnDelete(DeleteBehavior.SetNull);
    }
}

public class ProfitDistributionOwnerConfiguration : IEntityTypeConfiguration<ProfitDistributionOwner>
{
    public void Configure(EntityTypeBuilder<ProfitDistributionOwner> builder)
    {
        builder.ToTable("profit_distribution_owners");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(o => o.ShopId).HasColumnName("workspace_id");
        builder.Property(o => o.DisplayName).HasColumnName("display_name").IsRequired().HasMaxLength(120);
        builder.Property(o => o.ShopUserId).HasColumnName("workspace_user_id");
        builder.Property(o => o.SharePercent).HasColumnName("share_percent").HasPrecision(9, 4);
        builder.Property(o => o.DefaultSourcePocketId).HasColumnName("default_source_pocket_id");
        builder.Property(o => o.RoundingMode).HasColumnName("rounding_mode").HasConversion<string>().IsRequired().HasMaxLength(20);
        builder.Property(o => o.RoundingUnit).HasColumnName("rounding_unit").HasPrecision(18, 2).HasDefaultValue(1000m);
        builder.Property(o => o.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
        builder.Property(o => o.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(o => o.CreatedAt).HasColumnName("created_at");
        builder.Property(o => o.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(o => new { o.ShopId, o.IsActive, o.SortOrder });

        builder.HasOne(o => o.Shop).WithMany().HasForeignKey(o => o.ShopId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(o => o.ShopUser).WithMany().HasForeignKey(o => o.ShopUserId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(o => o.DefaultSourcePocket).WithMany().HasForeignKey(o => o.DefaultSourcePocketId).OnDelete(DeleteBehavior.SetNull);
    }
}

public class FinancialDistributionRunConfiguration : IEntityTypeConfiguration<FinancialDistributionRun>
{
    public void Configure(EntityTypeBuilder<FinancialDistributionRun> builder)
    {
        builder.ToTable("financial_distribution_runs");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(r => r.ShopId).HasColumnName("workspace_id");
        builder.Property(r => r.Year).HasColumnName("year");
        builder.Property(r => r.Month).HasColumnName("month");
        builder.Property(r => r.Status).HasColumnName("status").HasConversion<string>().IsRequired().HasMaxLength(20);
        builder.Property(r => r.BaseMode).HasColumnName("base_mode").HasConversion<string>().IsRequired().HasMaxLength(30).HasDefaultValue(DistributionBaseMode.CashBasis);
        builder.Property(r => r.ManualDistributableBaseAmount).HasColumnName("manual_distributable_base_amount").HasPrecision(18, 2);
        builder.Property(r => r.DistributableBaseAmount).HasColumnName("distributable_base_amount").HasPrecision(18, 2);
        builder.Property(r => r.AccrualProfitReference).HasColumnName("accrual_profit_reference").HasPrecision(18, 2);
        builder.Property(r => r.TotalAllocations).HasColumnName("total_allocations").HasPrecision(18, 2);
        builder.Property(r => r.TotalSavingsTransfers).HasColumnName("total_savings_transfers").HasPrecision(18, 2);
        builder.Property(r => r.TotalFloatReplenishment).HasColumnName("total_float_replenishment").HasPrecision(18, 2);
        builder.Property(r => r.StaffPayrollPaid).HasColumnName("staff_payroll_paid").HasPrecision(18, 2);
        builder.Property(r => r.StaffPayrollPending).HasColumnName("staff_payroll_pending").HasPrecision(18, 2);
        builder.Property(r => r.PayrollRoundingSweep).HasColumnName("payroll_rounding_sweep").HasPrecision(18, 2);
        builder.Property(r => r.OwnerPoolAmount).HasColumnName("owner_pool_amount").HasPrecision(18, 2);
        builder.Property(r => r.TotalOwnerDraws).HasColumnName("total_owner_draws").HasPrecision(18, 2);
        builder.Property(r => r.RoundingRemainderAmount).HasColumnName("rounding_remainder_amount").HasPrecision(18, 2);
        builder.Property(r => r.RemainderTargetPocketId).HasColumnName("remainder_target_pocket_id");
        builder.Property(r => r.CapitalReinvestmentAmount).HasColumnName("capital_reinvestment_amount").HasPrecision(18, 2);
        builder.Property(r => r.UnallocatedFinalBalance).HasColumnName("unallocated_final_balance").HasPrecision(18, 2);
        builder.Property(r => r.Notes).HasColumnName("notes").HasMaxLength(1000);
        builder.Property(r => r.SnapshotJson).HasColumnName("snapshot_json").IsRequired();
        builder.Property(r => r.ExecutedByUserId).HasColumnName("executed_by_user_id");
        builder.Property(r => r.ExecutedAt).HasColumnName("executed_at");
        builder.Property(r => r.VoidedByUserId).HasColumnName("voided_by_user_id");
        builder.Property(r => r.VoidedAt).HasColumnName("voided_at");
        builder.Property(r => r.VoidReason).HasColumnName("void_reason").HasMaxLength(500);
        builder.Property(r => r.CreatedAt).HasColumnName("created_at");
        builder.Property(r => r.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(r => new { r.ShopId, r.Year, r.Month, r.Status });

        builder.HasOne(r => r.Shop).WithMany().HasForeignKey(r => r.ShopId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(r => r.RemainderTargetPocket).WithMany().HasForeignKey(r => r.RemainderTargetPocketId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(r => r.ExecutedByUser).WithMany().HasForeignKey(r => r.ExecutedByUserId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(r => r.VoidedByUser).WithMany().HasForeignKey(r => r.VoidedByUserId).OnDelete(DeleteBehavior.SetNull);
    }
}

public class FinancialDistributionRunLineConfiguration : IEntityTypeConfiguration<FinancialDistributionRunLine>
{
    public void Configure(EntityTypeBuilder<FinancialDistributionRunLine> builder)
    {
        builder.ToTable("financial_distribution_run_lines");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(l => l.ShopId).HasColumnName("workspace_id");
        builder.Property(l => l.DistributionRunId).HasColumnName("distribution_run_id");
        builder.Property(l => l.LineKind).HasColumnName("line_kind").HasConversion<string>().IsRequired().HasMaxLength(30);
        builder.Property(l => l.SourceRuleId).HasColumnName("source_rule_id");
        builder.Property(l => l.OwnerId).HasColumnName("owner_id");
        builder.Property(l => l.Label).HasColumnName("label").IsRequired().HasMaxLength(160);
        builder.Property(l => l.ComputedAmount).HasColumnName("computed_amount").HasPrecision(18, 2);
        builder.Property(l => l.RoundingAdjustment).HasColumnName("rounding_adjustment").HasPrecision(18, 2);
        builder.Property(l => l.FinalAmount).HasColumnName("final_amount").HasPrecision(18, 2);
        builder.Property(l => l.IsOverridden).HasColumnName("is_overridden").HasDefaultValue(false);
        builder.Property(l => l.IsSkipped).HasColumnName("is_skipped").HasDefaultValue(false);
        builder.Property(l => l.SourcePocketId).HasColumnName("source_pocket_id");
        builder.Property(l => l.TargetPocketId).HasColumnName("target_pocket_id");
        builder.Property(l => l.CostCategoryId).HasColumnName("cost_category_id");
        builder.Property(l => l.GeneratedTransactionId).HasColumnName("generated_transaction_id");
        builder.Property(l => l.TransferGroupKey).HasColumnName("transfer_group_key").HasMaxLength(64);
        builder.Property(l => l.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
        builder.Property(l => l.Notes).HasColumnName("notes").HasMaxLength(500);

        builder.HasIndex(l => new { l.ShopId, l.DistributionRunId, l.SortOrder });

        builder.HasOne(l => l.Shop).WithMany().HasForeignKey(l => l.ShopId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(l => l.DistributionRun).WithMany(r => r.Lines).HasForeignKey(l => l.DistributionRunId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(l => l.SourceRule).WithMany().HasForeignKey(l => l.SourceRuleId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(l => l.Owner).WithMany().HasForeignKey(l => l.OwnerId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(l => l.SourcePocket).WithMany().HasForeignKey(l => l.SourcePocketId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(l => l.TargetPocket).WithMany().HasForeignKey(l => l.TargetPocketId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(l => l.CostCategory).WithMany().HasForeignKey(l => l.CostCategoryId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(l => l.GeneratedTransaction).WithMany().HasForeignKey(l => l.GeneratedTransactionId).OnDelete(DeleteBehavior.SetNull);
    }
}
