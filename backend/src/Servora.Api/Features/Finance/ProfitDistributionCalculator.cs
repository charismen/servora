namespace Servora.Api.Features.Finance;

public sealed record DistributionRuleInput(
    int RuleId,
    string Name,
    string? Code,
    DistributionRuleType RuleType,
    DistributionActionType ActionType,
    decimal? Percentage,
    decimal? FixedAmount,
    DistributionHeadcountSource HeadcountSource,
    int? ManualHeadcount,
    int? DefaultSourcePocketId,
    int? TargetPocketId,
    int? CostCategoryId,
    DistributionRoundingMode RoundingMode,
    decimal RoundingUnit,
    int SortOrder);

public sealed record DistributionOwnerInput(
    int OwnerId,
    string DisplayName,
    int? ShopUserId,
    decimal SharePercent,
    int? DefaultSourcePocketId,
    DistributionRoundingMode RoundingMode,
    decimal RoundingUnit,
    int SortOrder);

public sealed record DistributionFloatPocketInput(
    int PocketId,
    string Name,
    decimal CurrentBalance,
    decimal? TargetFloatBalance);

public sealed record DistributionLineOverride(
    decimal? FinalAmount,
    bool IsSkipped,
    int? SourcePocketId = null,
    int? TargetPocketId = null,
    int? CostCategoryId = null,
    string? Notes = null);

public sealed record DistributionCalculationInput(
    decimal DistributableBase,
    decimal PayrollPaid,
    decimal PayrollPending,
    bool IncludePendingPayroll,
    bool PayrollAlreadyDeductedInBase,
    IReadOnlyList<DistributionRuleInput> Rules,
    IReadOnlyList<DistributionOwnerInput> Owners,
    IReadOnlyList<DistributionFloatPocketInput> FloatPockets,
    int ActiveShopUsersCount,
    int ActiveNonOwnerStaffCount,
    int? DefaultSourcePocketId,
    int? RemainderTargetPocketId,
    IReadOnlyDictionary<string, DistributionLineOverride>? OverridesByKey = null,
    int DecimalPlaces = 2);

public sealed record DistributionComputedLine(
    string Key,
    DistributionLineKind LineKind,
    int? SourceRuleId,
    int? OwnerId,
    string Label,
    decimal ComputedAmount,
    decimal RoundingAdjustment,
    decimal FinalAmount,
    bool IsOverridden,
    bool IsSkipped,
    int? SourcePocketId,
    int? TargetPocketId,
    int? CostCategoryId,
    DistributionActionType? ActionType,
    int SortOrder,
    string? Notes);

public sealed record DistributionCalculationResult(
    decimal DistributableBaseAmount,
    decimal TotalAllocations,
    decimal TotalSavingsTransfers,
    decimal TotalFloatReplenishment,
    decimal StaffPayrollPaid,
    decimal StaffPayrollPending,
    decimal PayrollDeductionTotal,
    decimal PayrollRoundingSweep,
    decimal OwnerPoolAmount,
    decimal TotalOwnerDraws,
    decimal RoundingRemainderAmount,
    decimal CapitalReinvestmentAmount,
    decimal UnallocatedFinalBalance,
    IReadOnlyList<DistributionComputedLine> Lines);

public static class ProfitDistributionCalculator
{
    public static string BuildRuleOverrideKey(int ruleId) => $"rule:{ruleId}";
    public static string BuildOwnerOverrideKey(int ownerId) => $"owner:{ownerId}";
    public const string PayrollDeductionKey = "payroll:deduction";
    public const string PayrollSweepKey = "payroll:sweep";
    public const string RemainderSweepKey = "remainder:sweep";
    public const string CapitalReinvestmentKey = "capital:reinvestment";

    public static decimal ApplyRounding(
        decimal amount,
        DistributionRoundingMode mode,
        decimal unit,
        int decimalPlaces = 2)
    {
        var roundedRaw = FinancialLedgerCalculator.RoundMoney(amount, decimalPlaces);
        if (mode == DistributionRoundingMode.None || unit <= 0m)
            return roundedRaw;

        var nonNegative = Math.Max(0m, roundedRaw);
        var ratio = nonNegative / unit;

        var result = mode switch
        {
            DistributionRoundingMode.RoundUp => Math.Ceiling(ratio) * unit,
            DistributionRoundingMode.RoundDown => Math.Floor(ratio) * unit,
            DistributionRoundingMode.RoundNearest => Math.Round(ratio, 0, MidpointRounding.AwayFromZero) * unit,
            _ => nonNegative
        };

        return FinancialLedgerCalculator.RoundMoney(result, decimalPlaces);
    }

    public static DistributionCalculationResult Calculate(DistributionCalculationInput input)
    {
        var dp = Math.Clamp(input.DecimalPlaces, 0, 4);
        var overrides = input.OverridesByKey ?? new Dictionary<string, DistributionLineOverride>(StringComparer.OrdinalIgnoreCase);

        var distributableBase = FinancialLedgerCalculator.RoundMoney(input.DistributableBase, dp);
        var remainingPool = Math.Max(0m, distributableBase);

        var lines = new List<DistributionComputedLine>();
        var sortCursor = 0;

        decimal totalAllocations = 0m;
        decimal totalSavingsTransfers = 0m;
        decimal totalFloatReplenishment = 0m;

        // 1. Rules ordered by stage & SortOrder:
        //    PercentageOfBase -> FixedAmount & PerHeadcount -> OperationalFloatReplenishment
        var orderedRules = input.Rules
            .OrderBy(r => r.RuleType switch
            {
                DistributionRuleType.PercentageOfBase => 1,
                DistributionRuleType.FixedAmount => 2,
                DistributionRuleType.PerHeadcount => 2,
                DistributionRuleType.OperationalFloatReplenishment => 3,
                _ => 4
            })
            .ThenBy(r => r.SortOrder)
            .ThenBy(r => r.RuleId)
            .ToList();

        foreach (var rule in orderedRules)
        {
            var lineKind = rule.RuleType switch
            {
                DistributionRuleType.PercentageOfBase => DistributionLineKind.PercentageAllocation,
                DistributionRuleType.FixedAmount => DistributionLineKind.FixedSavings,
                DistributionRuleType.PerHeadcount => DistributionLineKind.PerHeadcountSavings,
                DistributionRuleType.OperationalFloatReplenishment => DistributionLineKind.FloatReplenishment,
                _ => DistributionLineKind.FixedSavings
            };

            decimal rawComputed = rule.RuleType switch
            {
                DistributionRuleType.PercentageOfBase =>
                    Math.Max(0m, distributableBase) * Math.Max(0m, rule.Percentage ?? 0m) / 100m,

                DistributionRuleType.FixedAmount =>
                    Math.Max(0m, rule.FixedAmount ?? 0m),

                DistributionRuleType.PerHeadcount =>
                    Math.Max(0m, rule.FixedAmount ?? 0m) * ResolveHeadcount(rule, input),

                DistributionRuleType.OperationalFloatReplenishment =>
                    ResolveFloatDeficit(rule, input.FloatPockets),

                _ => 0m
            };

            var rounded = ApplyRounding(rawComputed, rule.RoundingMode, rule.RoundingUnit, dp);
            var cappedComputed = FinancialLedgerCalculator.RoundMoney(Math.Min(rounded, Math.Max(0m, remainingPool)), dp);
            var key = BuildRuleOverrideKey(rule.RuleId);

            overrides.TryGetValue(key, out var ov);
            var isSkipped = ov?.IsSkipped ?? false;
            var isOverridden = ov is not null && (ov.IsSkipped || (ov.FinalAmount.HasValue && FinancialLedgerCalculator.RoundMoney(ov.FinalAmount.Value, dp) != cappedComputed));

            var finalAmount = isSkipped
                ? 0m
                : FinancialLedgerCalculator.RoundMoney(Math.Max(0m, ov?.FinalAmount ?? cappedComputed), dp);

            var adjustment = FinancialLedgerCalculator.RoundMoney(finalAmount - cappedComputed, dp);
            var sourcePocketId = ov?.SourcePocketId ?? rule.DefaultSourcePocketId ?? input.DefaultSourcePocketId;
            var targetPocketId = ov?.TargetPocketId ?? rule.TargetPocketId;
            var costCategoryId = ov?.CostCategoryId ?? rule.CostCategoryId;

            if (!isSkipped && finalAmount > 0m)
            {
                remainingPool = FinancialLedgerCalculator.RoundMoney(Math.Max(0m, remainingPool - finalAmount), dp);
                if (rule.RuleType == DistributionRuleType.OperationalFloatReplenishment)
                {
                    totalFloatReplenishment = FinancialLedgerCalculator.RoundMoney(totalFloatReplenishment + finalAmount, dp);
                }
                else if (rule.ActionType == DistributionActionType.AllocationExpense)
                {
                    totalAllocations = FinancialLedgerCalculator.RoundMoney(totalAllocations + finalAmount, dp);
                }
                else
                {
                    totalSavingsTransfers = FinancialLedgerCalculator.RoundMoney(totalSavingsTransfers + finalAmount, dp);
                }
            }

            lines.Add(new DistributionComputedLine(
                key,
                lineKind,
                rule.RuleId,
                null,
                rule.Name,
                cappedComputed,
                adjustment,
                finalAmount,
                isOverridden,
                isSkipped,
                sourcePocketId,
                rule.ActionType == DistributionActionType.TransferToPocket ? targetPocketId : null,
                rule.ActionType == DistributionActionType.AllocationExpense ? costCategoryId : null,
                rule.ActionType,
                ++sortCursor,
                ov?.Notes));
        }

        // 2. Payroll Deduction (only deducted from waterfall pool when base hasn't already subtracted payroll)
        var paidPayroll = FinancialLedgerCalculator.RoundMoney(Math.Max(0m, input.PayrollPaid), dp);
        var pendingPayroll = FinancialLedgerCalculator.RoundMoney(Math.Max(0m, input.PayrollPending), dp);
        var rawPayrollNeed = input.PayrollAlreadyDeductedInBase
            ? 0m
            : FinancialLedgerCalculator.RoundMoney(paidPayroll + (input.IncludePendingPayroll ? pendingPayroll : 0m), dp);

        var computedPayrollDeduction = FinancialLedgerCalculator.RoundMoney(Math.Min(rawPayrollNeed, Math.Max(0m, remainingPool)), dp);
        overrides.TryGetValue(PayrollDeductionKey, out var payrollOv);
        var payrollSkipped = payrollOv?.IsSkipped ?? false;
        var payrollOverridden = payrollOv is not null && (payrollOv.IsSkipped || (payrollOv.FinalAmount.HasValue && FinancialLedgerCalculator.RoundMoney(payrollOv.FinalAmount.Value, dp) != computedPayrollDeduction));
        var finalPayrollDeduction = payrollSkipped
            ? 0m
            : FinancialLedgerCalculator.RoundMoney(Math.Max(0m, payrollOv?.FinalAmount ?? computedPayrollDeduction), dp);

        if (!input.PayrollAlreadyDeductedInBase || rawPayrollNeed > 0m || finalPayrollDeduction > 0m)
        {
            remainingPool = FinancialLedgerCalculator.RoundMoney(Math.Max(0m, remainingPool - finalPayrollDeduction), dp);
            lines.Add(new DistributionComputedLine(
                PayrollDeductionKey,
                DistributionLineKind.PayrollDeduction,
                null,
                null,
                "Staff Payroll Deduction",
                computedPayrollDeduction,
                FinancialLedgerCalculator.RoundMoney(finalPayrollDeduction - computedPayrollDeduction, dp),
                finalPayrollDeduction,
                payrollOverridden,
                payrollSkipped,
                payrollOv?.SourcePocketId ?? input.DefaultSourcePocketId,
                null,
                null,
                null,
                ++sortCursor,
                payrollOv?.Notes));
        }

        // Optional Payroll Rounding Sweep override if user added one
        decimal payrollSweepAmount = 0m;
        if (overrides.TryGetValue(PayrollSweepKey, out var payrollSweepOv) && !payrollSweepOv.IsSkipped && (payrollSweepOv.FinalAmount ?? 0m) > 0m)
        {
            payrollSweepAmount = FinancialLedgerCalculator.RoundMoney(payrollSweepOv.FinalAmount!.Value, dp);
            remainingPool = FinancialLedgerCalculator.RoundMoney(Math.Max(0m, remainingPool - payrollSweepAmount), dp);
            lines.Add(new DistributionComputedLine(
                PayrollSweepKey,
                DistributionLineKind.PayrollRoundingSweep,
                null,
                null,
                "Payroll Rounding Sweep",
                0m,
                payrollSweepAmount,
                payrollSweepAmount,
                true,
                false,
                payrollSweepOv.SourcePocketId ?? input.DefaultSourcePocketId,
                payrollSweepOv.TargetPocketId ?? input.RemainderTargetPocketId,
                null,
                DistributionActionType.TransferToPocket,
                ++sortCursor,
                payrollSweepOv.Notes));
        }

        // 3. Owner Pool & Owner Shares
        var ownerPool = FinancialLedgerCalculator.RoundMoney(Math.Max(0m, remainingPool), dp);
        decimal totalOwnerDraws = 0m;

        var orderedOwners = input.Owners
            .OrderBy(o => o.SortOrder)
            .ThenBy(o => o.OwnerId)
            .ToList();

        foreach (var owner in orderedOwners)
        {
            var rawShare = ownerPool * Math.Max(0m, owner.SharePercent) / 100m;
            var roundedShare = ApplyRounding(rawShare, owner.RoundingMode, owner.RoundingUnit, dp);
            var availableForOwner = FinancialLedgerCalculator.RoundMoney(Math.Max(0m, remainingPool), dp);
            var computedShare = FinancialLedgerCalculator.RoundMoney(Math.Min(roundedShare, availableForOwner), dp);

            var key = BuildOwnerOverrideKey(owner.OwnerId);
            overrides.TryGetValue(key, out var ov);
            var isSkipped = ov?.IsSkipped ?? false;
            var isOverridden = ov is not null && (ov.IsSkipped || (ov.FinalAmount.HasValue && FinancialLedgerCalculator.RoundMoney(ov.FinalAmount.Value, dp) != computedShare));
            var finalShare = isSkipped
                ? 0m
                : FinancialLedgerCalculator.RoundMoney(Math.Max(0m, ov?.FinalAmount ?? computedShare), dp);

            if (!isSkipped && finalShare > 0m)
            {
                remainingPool = FinancialLedgerCalculator.RoundMoney(Math.Max(0m, remainingPool - finalShare), dp);
                totalOwnerDraws = FinancialLedgerCalculator.RoundMoney(totalOwnerDraws + finalShare, dp);
            }

            lines.Add(new DistributionComputedLine(
                key,
                DistributionLineKind.OwnerShare,
                null,
                owner.OwnerId,
                owner.DisplayName,
                computedShare,
                FinancialLedgerCalculator.RoundMoney(finalShare - computedShare, dp),
                finalShare,
                isOverridden,
                isSkipped,
                ov?.SourcePocketId ?? owner.DefaultSourcePocketId ?? input.DefaultSourcePocketId,
                null,
                null,
                null,
                ++sortCursor,
                ov?.Notes));
        }

        // 4. Remainder Sweep & Capital Reinvestment
        var roundingRemainder = FinancialLedgerCalculator.RoundMoney(Math.Max(0m, remainingPool), dp);
        decimal remainderSweepFinal = 0m;
        decimal capitalReinvestment = 0m;

        if (roundingRemainder > 0m || overrides.ContainsKey(RemainderSweepKey))
        {
            overrides.TryGetValue(RemainderSweepKey, out var sweepOv);
            var sweepTargetId = sweepOv?.TargetPocketId ?? input.RemainderTargetPocketId;
            var hasSweepTarget = sweepTargetId.HasValue;

            if (hasSweepTarget)
            {
                var computedSweep = roundingRemainder;
                var isSkipped = sweepOv?.IsSkipped ?? false;
                var isOverridden = sweepOv is not null && (sweepOv.IsSkipped || (sweepOv.FinalAmount.HasValue && FinancialLedgerCalculator.RoundMoney(sweepOv.FinalAmount.Value, dp) != computedSweep));
                remainderSweepFinal = isSkipped
                    ? 0m
                    : FinancialLedgerCalculator.RoundMoney(Math.Max(0m, sweepOv?.FinalAmount ?? computedSweep), dp);

                if (!isSkipped && remainderSweepFinal > 0m)
                {
                    remainingPool = FinancialLedgerCalculator.RoundMoney(Math.Max(0m, remainingPool - remainderSweepFinal), dp);
                    totalSavingsTransfers = FinancialLedgerCalculator.RoundMoney(totalSavingsTransfers + remainderSweepFinal, dp);
                }

                lines.Add(new DistributionComputedLine(
                    RemainderSweepKey,
                    DistributionLineKind.RemainderSweep,
                    null,
                    null,
                    "Remainder Sweep",
                    computedSweep,
                    FinancialLedgerCalculator.RoundMoney(remainderSweepFinal - computedSweep, dp),
                    remainderSweepFinal,
                    isOverridden,
                    isSkipped,
                    sweepOv?.SourcePocketId ?? input.DefaultSourcePocketId,
                    sweepTargetId,
                    null,
                    DistributionActionType.TransferToPocket,
                    ++sortCursor,
                    sweepOv?.Notes));
            }
        }

        // Any remaining positive pool after Remainder Sweep is recorded as Capital Reinvestment (retained in workspace)
        var unallocatedAfterSweep = FinancialLedgerCalculator.RoundMoney(Math.Max(0m, remainingPool), dp);
        if (unallocatedAfterSweep > 0m || overrides.ContainsKey(CapitalReinvestmentKey))
        {
            overrides.TryGetValue(CapitalReinvestmentKey, out var capOv);
            var isSkipped = capOv?.IsSkipped ?? false;
            var isOverridden = capOv is not null && (capOv.IsSkipped || (capOv.FinalAmount.HasValue && FinancialLedgerCalculator.RoundMoney(capOv.FinalAmount.Value, dp) != unallocatedAfterSweep));
            capitalReinvestment = isSkipped
                ? 0m
                : FinancialLedgerCalculator.RoundMoney(Math.Max(0m, capOv?.FinalAmount ?? unallocatedAfterSweep), dp);

            if (!isSkipped && capitalReinvestment > 0m)
            {
                remainingPool = FinancialLedgerCalculator.RoundMoney(Math.Max(0m, remainingPool - capitalReinvestment), dp);
            }

            lines.Add(new DistributionComputedLine(
                CapitalReinvestmentKey,
                DistributionLineKind.CapitalReinvestment,
                null,
                null,
                "Retained Capital / Reinvestment",
                unallocatedAfterSweep,
                FinancialLedgerCalculator.RoundMoney(capitalReinvestment - unallocatedAfterSweep, dp),
                capitalReinvestment,
                isOverridden,
                isSkipped,
                capOv?.SourcePocketId ?? input.DefaultSourcePocketId,
                null,
                null,
                null,
                ++sortCursor,
                capOv?.Notes));
        }

        var unallocatedFinal = FinancialLedgerCalculator.RoundMoney(Math.Max(0m, remainingPool), dp);

        return new DistributionCalculationResult(
            distributableBase,
            totalAllocations,
            totalSavingsTransfers,
            totalFloatReplenishment,
            paidPayroll,
            pendingPayroll,
            finalPayrollDeduction,
            payrollSweepAmount,
            ownerPool,
            totalOwnerDraws,
            roundingRemainder,
            capitalReinvestment,
            unallocatedFinal,
            lines);
    }

    private static int ResolveHeadcount(DistributionRuleInput rule, DistributionCalculationInput input)
    {
        return rule.HeadcountSource switch
        {
            DistributionHeadcountSource.ActiveShopUsers => Math.Max(0, input.ActiveShopUsersCount),
            DistributionHeadcountSource.ActiveNonOwnerStaff => Math.Max(0, input.ActiveNonOwnerStaffCount),
            DistributionHeadcountSource.ManualCount => Math.Max(0, rule.ManualHeadcount ?? 0),
            _ => 0
        };
    }

    private static decimal ResolveFloatDeficit(
        DistributionRuleInput rule,
        IReadOnlyList<DistributionFloatPocketInput> floatPockets)
    {
        if (rule.TargetPocketId.HasValue)
        {
            var pocket = floatPockets.FirstOrDefault(p => p.PocketId == rule.TargetPocketId.Value);
            if (pocket is null || !pocket.TargetFloatBalance.HasValue)
                return 0m;
            return Math.Max(0m, pocket.TargetFloatBalance.Value - pocket.CurrentBalance);
        }

        return floatPockets
            .Where(p => p.TargetFloatBalance.HasValue)
            .Sum(p => Math.Max(0m, p.TargetFloatBalance!.Value - p.CurrentBalance));
    }
}
