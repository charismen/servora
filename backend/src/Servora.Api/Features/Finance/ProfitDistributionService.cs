using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Servora.Api.Features.Identity.Users;
using Servora.Api.Features.Payroll;
using Servora.Api.Features.Settings;
using Servora.Api.Features.Shops;
using Servora.Api.Infrastructure.Activity;
using Servora.Api.Infrastructure.Data;

namespace Servora.Api.Features.Finance;

public sealed record DistributionSummaryDto(
    int? RunId,
    string Status,
    decimal DistributableBaseAmount,
    decimal OwnerPoolAmount,
    decimal TotalOwnerDraws,
    decimal TotalSavingsTransfers,
    decimal TotalAllocations,
    decimal UnallocatedFinalBalance,
    DateTimeOffset? ExecutedAt);

public sealed record DistributionConfigDto(
    int Id,
    string BaseMode,
    int? DefaultSourcePocketId,
    string? DefaultSourcePocketName,
    int? RemainderTargetPocketId,
    string? RemainderTargetPocketName,
    string DefaultOwnerRoundingMode,
    decimal DefaultOwnerRoundingUnit,
    bool IncludePendingPayroll,
    bool WarnCashExceedsAccrual);

public sealed record DistributionRuleDto(
    int Id,
    string Name,
    string? Code,
    string RuleType,
    string ActionType,
    decimal? Percentage,
    decimal? FixedAmount,
    string HeadcountSource,
    int? ManualHeadcount,
    int? DefaultSourcePocketId,
    string? DefaultSourcePocketName,
    int? TargetPocketId,
    string? TargetPocketName,
    int? CostCategoryId,
    string? CostCategoryName,
    string RoundingMode,
    decimal RoundingUnit,
    int SortOrder,
    bool IsActive);

public sealed record DistributionOwnerDto(
    int Id,
    string DisplayName,
    int? ShopUserId,
    string? ShopUserFullName,
    decimal SharePercent,
    int? DefaultSourcePocketId,
    string? DefaultSourcePocketName,
    string RoundingMode,
    decimal RoundingUnit,
    int SortOrder,
    bool IsActive);

public sealed record DistributionRunLineDto(
    int? Id,
    string Key,
    string LineKind,
    int? SourceRuleId,
    int? OwnerId,
    string Label,
    decimal ComputedAmount,
    decimal RoundingAdjustment,
    decimal FinalAmount,
    bool IsOverridden,
    bool IsSkipped,
    int? SourcePocketId,
    string? SourcePocketName,
    int? TargetPocketId,
    string? TargetPocketName,
    int? CostCategoryId,
    string? CostCategoryName,
    int? GeneratedTransactionId,
    string? TransferGroupKey,
    int SortOrder,
    string? Notes);

public sealed record DistributionRunDto(
    int Id,
    int Year,
    int Month,
    string Status,
    string BaseMode,
    decimal? ManualDistributableBaseAmount,
    decimal DistributableBaseAmount,
    decimal AccrualProfitReference,
    decimal TotalAllocations,
    decimal TotalSavingsTransfers,
    decimal TotalFloatReplenishment,
    decimal StaffPayrollPaid,
    decimal StaffPayrollPending,
    decimal PayrollRoundingSweep,
    decimal OwnerPoolAmount,
    decimal TotalOwnerDraws,
    decimal RoundingRemainderAmount,
    int? RemainderTargetPocketId,
    string? RemainderTargetPocketName,
    decimal CapitalReinvestmentAmount,
    decimal UnallocatedFinalBalance,
    string? Notes,
    string? ExecutedByName,
    DateTimeOffset? ExecutedAt,
    string? VoidedByName,
    DateTimeOffset? VoidedAt,
    string? VoidReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    IReadOnlyList<DistributionRunLineDto> Lines);

public sealed record MonthlyDistributionDto(
    int Year,
    int Month,
    string MonthLabel,
    bool IsMonthClosed,
    string BaseMode,
    decimal? ManualDistributableBaseAmount,
    decimal CashDistributableBaseReference,
    decimal AccrualOperatingProfitReference,
    bool IsCashProfitAboveAccrual,
    decimal CashVsAccrualDelta,
    bool WarnCashExceedsAccrual,
    int ActiveShopUsersCount,
    int ActiveNonOwnerStaffCount,
    DistributionConfigDto Config,
    IReadOnlyList<DistributionRuleDto> Rules,
    IReadOnlyList<DistributionOwnerDto> Owners,
    IReadOnlyList<DistributionFloatPocketInput> FloatPockets,
    DistributionRunDto? CurrentRun,
    DistributionCalculationResult Preview);

public sealed record DistributionLineOverrideInput(
    string Key,
    decimal? FinalAmount,
    bool IsSkipped,
    int? SourcePocketId = null,
    int? TargetPocketId = null,
    int? CostCategoryId = null,
    string? Notes = null);

public sealed record SaveDistributionDraftRequest(
    string? BaseMode,
    decimal? ManualDistributableBaseAmount,
    int? RemainderTargetPocketId,
    string? Notes,
    IReadOnlyList<DistributionLineOverrideInput>? Overrides);

public sealed record ExecuteDistributionRequest(
    string? BaseMode,
    decimal? ManualDistributableBaseAmount,
    int? RemainderTargetPocketId,
    DateTimeOffset? ExecutionDate,
    string? Notes,
    IReadOnlyList<DistributionLineOverrideInput>? Overrides);

public static class ProfitDistributionService
{
    public static async Task<ProfitDistributionConfig> GetOrInitializeConfigAsync(
        AppDbContext context,
        int shopId,
        CancellationToken cancellationToken = default)
    {
        var config = await context.ProfitDistributionConfigs
            .Include(c => c.DefaultSourcePocket)
            .Include(c => c.RemainderTargetPocket)
            .FirstOrDefaultAsync(c => c.ShopId == shopId, cancellationToken);

        if (config is not null)
            return config;

        var (currencyCode, _) = await TransactionLedgerService.GetShopCurrencyAsync(context, shopId, cancellationToken);
        var defaultUnit = CurrencyCountryCatalog.GetDefaultRoundingIncrement(currencyCode);
        var defaultRoundingMode = defaultUnit >= 10m
            ? DistributionRoundingMode.RoundDown
            : DistributionRoundingMode.None;

        var activePockets = await context.FinancialPockets
            .AsNoTracking()
            .Where(p => p.ShopId == shopId && p.IsActive && p.ArchivedAt == null)
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.Id)
            .ToListAsync(cancellationToken);

        var defaultSource = activePockets.FirstOrDefault(p => p.PocketType == PocketType.Bank)
            ?? activePockets.FirstOrDefault(p => p.PocketType == PocketType.Cash)
            ?? activePockets.FirstOrDefault();

        var savingsPocket = activePockets.FirstOrDefault(p => p.PocketType == PocketType.Savings);

        config = new ProfitDistributionConfig
        {
            ShopId = shopId,
            BaseMode = DistributionBaseMode.CashBasis,
            DefaultSourcePocketId = defaultSource?.Id,
            RemainderTargetPocketId = savingsPocket?.Id,
            DefaultOwnerRoundingMode = defaultRoundingMode,
            DefaultOwnerRoundingUnit = defaultUnit,
            IncludePendingPayroll = true,
            WarnCashExceedsAccrual = true
        };

        context.ProfitDistributionConfigs.Add(config);
        await context.SaveChangesAsync(cancellationToken);

        return await context.ProfitDistributionConfigs
            .Include(c => c.DefaultSourcePocket)
            .Include(c => c.RemainderTargetPocket)
            .FirstAsync(c => c.Id == config.Id, cancellationToken);
    }

    public static async Task<DistributionSummaryDto?> GetMonthlySummaryAsync(
        AppDbContext context,
        int shopId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var run = await context.FinancialDistributionRuns
            .AsNoTracking()
            .Where(r => r.ShopId == shopId && r.Year == year && r.Month == month && r.Status != DistributionRunStatus.Voided)
            .OrderByDescending(r => r.Status == DistributionRunStatus.Executed)
            .ThenByDescending(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (run is null)
            return null;

        return new DistributionSummaryDto(
            run.Id,
            run.Status.ToString(),
            run.DistributableBaseAmount,
            run.OwnerPoolAmount,
            run.TotalOwnerDraws,
            run.TotalSavingsTransfers,
            run.TotalAllocations,
            run.UnallocatedFinalBalance,
            run.ExecutedAt);
    }

    public static async Task<MonthlyDistributionDto> BuildMonthlyDistributionAsync(
        AppDbContext context,
        PayrollCalculationService payrollService,
        int shopId,
        int year,
        int month,
        MonthlyFinancialReportDto? existingReport = null,
        CancellationToken cancellationToken = default)
    {
        return await BuildMonthlyDistributionInternalAsync(
            context,
            payrollService,
            shopId,
            year,
            month,
            existingReport,
            overrideBaseMode: null,
            overrideManualBase: null,
            overrideRemainderPocketId: null,
            inlineOverrides: null,
            cancellationToken);
    }

    internal static async Task<MonthlyDistributionDto> BuildMonthlyDistributionInternalAsync(
        AppDbContext context,
        PayrollCalculationService payrollService,
        int shopId,
        int year,
        int month,
        MonthlyFinancialReportDto? existingReport = null,
        DistributionBaseMode? overrideBaseMode = null,
        decimal? overrideManualBase = null,
        int? overrideRemainderPocketId = null,
        IReadOnlyDictionary<string, DistributionLineOverride>? inlineOverrides = null,
        CancellationToken cancellationToken = default)
    {
        var report = existingReport ?? await TransactionLedgerService.BuildMonthlyReportAsync(
            context, payrollService, shopId, year, month, cancellationToken);

        var (_, decimalPlaces) = await TransactionLedgerService.GetShopCurrencyAsync(context, shopId, cancellationToken);
        var config = await GetOrInitializeConfigAsync(context, shopId, cancellationToken);

        var rules = await context.ProfitDistributionRules
            .AsNoTracking()
            .Include(r => r.DefaultSourcePocket)
            .Include(r => r.TargetPocket)
            .Include(r => r.CostCategory)
            .Where(r => r.ShopId == shopId)
            .OrderBy(r => r.SortOrder)
            .ThenBy(r => r.Id)
            .ToListAsync(cancellationToken);

        var owners = await context.ProfitDistributionOwners
            .AsNoTracking()
            .Include(o => o.ShopUser).ThenInclude(su => su!.User)
            .Include(o => o.DefaultSourcePocket)
            .Where(o => o.ShopId == shopId)
            .OrderBy(o => o.SortOrder)
            .ThenBy(o => o.Id)
            .ToListAsync(cancellationToken);

        var pockets = await context.FinancialPockets
            .AsNoTracking()
            .Where(p => p.ShopId == shopId && p.IsActive && p.ArchivedAt == null)
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.Id)
            .ToListAsync(cancellationToken);

        var pocketNames = await context.FinancialPockets
            .AsNoTracking()
            .Where(p => p.ShopId == shopId)
            .ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);

        var categoryNames = await context.CostCategories
            .AsNoTracking()
            .Where(c => c.ShopId == shopId)
            .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);

        var balances = await TransactionLedgerService.GetPocketBalancesAsync(context, shopId, cancellationToken: cancellationToken);
        var balanceMap = balances.Pockets.ToDictionary(p => p.Id, p => p.CurrentBalance);

        var floatPockets = pockets
            .Where(p => p.IsOperationalFloat)
            .Select(p => new DistributionFloatPocketInput(
                p.Id,
                p.Name,
                balanceMap.GetValueOrDefault(p.Id, p.OpeningBalance),
                p.TargetFloatBalance))
            .ToList();

        var activeShopUsers = await context.ShopUsers
            .AsNoTracking()
            .Where(su => su.ShopId == shopId && su.Status == ShopUserStatus.Active)
            .Select(su => su.Id)
            .ToListAsync(cancellationToken);

        var ownerShopUserIds = owners
            .Where(o => o.IsActive && o.ShopUserId.HasValue)
            .Select(o => o.ShopUserId!.Value)
            .ToHashSet();

        var activeShopUsersCount = activeShopUsers.Count;
        var activeNonOwnerStaffCount = activeShopUsers.Count(id => !ownerShopUserIds.Contains(id));

        var currentRun = await context.FinancialDistributionRuns
            .AsNoTracking()
            .Include(r => r.ExecutedByUser)
            .Include(r => r.VoidedByUser)
            .Include(r => r.RemainderTargetPocket)
            .Include(r => r.Lines)
                .ThenInclude(l => l.SourcePocket)
            .Include(r => r.Lines)
                .ThenInclude(l => l.TargetPocket)
            .Include(r => r.Lines)
                .ThenInclude(l => l.CostCategory)
            .Where(r => r.ShopId == shopId && r.Year == year && r.Month == month && r.Status != DistributionRunStatus.Voided)
            .OrderByDescending(r => r.Status == DistributionRunStatus.Executed)
            .ThenByDescending(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var effectiveBaseMode = overrideBaseMode ?? currentRun?.BaseMode ?? config.BaseMode;
        var effectiveManualBase = overrideManualBase ?? currentRun?.ManualDistributableBaseAmount;
        var effectiveRemainderTargetId = overrideRemainderPocketId ?? currentRun?.RemainderTargetPocketId ?? config.RemainderTargetPocketId;

        var distributableBase = ResolveDistributableBase(
            effectiveBaseMode,
            report.Pnl.DistributableBase,
            report.Pnl.AccrualOperatingProfit,
            effectiveManualBase,
            decimalPlaces);

        IReadOnlyDictionary<string, DistributionLineOverride>? effectiveOverrides = inlineOverrides;
        if (effectiveOverrides is null && currentRun is not null && currentRun.Lines.Count > 0)
        {
            var dict = new Dictionary<string, DistributionLineOverride>(StringComparer.OrdinalIgnoreCase);
            foreach (var line in currentRun.Lines)
            {
                var key = ResolveLineKey(line);
                if (key is not null)
                {
                    dict[key] = new DistributionLineOverride(
                        line.FinalAmount,
                        line.IsSkipped,
                        line.SourcePocketId,
                        line.TargetPocketId,
                        line.CostCategoryId,
                        line.Notes);
                }
            }
            effectiveOverrides = dict;
        }

        var calcInput = new DistributionCalculationInput(
            distributableBase,
            report.Pnl.PayrollPaidTotal,
            report.Pnl.PendingPayrollEstimate,
            config.IncludePendingPayroll,
            PayrollAlreadyDeductedInBase: effectiveBaseMode == DistributionBaseMode.AccrualOperatingProfit,
            rules.Where(r => r.IsActive).Select(r => new DistributionRuleInput(
                r.Id,
                r.Name,
                r.Code,
                r.RuleType,
                r.ActionType,
                r.Percentage,
                r.FixedAmount,
                r.HeadcountSource,
                r.ManualHeadcount,
                r.DefaultSourcePocketId,
                r.TargetPocketId,
                r.CostCategoryId,
                r.RoundingMode,
                r.RoundingUnit,
                r.SortOrder)).ToList(),
            owners.Where(o => o.IsActive).Select(o => new DistributionOwnerInput(
                o.Id,
                o.DisplayName,
                o.ShopUserId,
                o.SharePercent,
                o.DefaultSourcePocketId,
                o.RoundingMode,
                o.RoundingUnit,
                o.SortOrder)).ToList(),
            floatPockets,
            activeShopUsersCount,
            activeNonOwnerStaffCount,
            config.DefaultSourcePocketId,
            effectiveRemainderTargetId,
            effectiveOverrides,
            decimalPlaces);

        var preview = ProfitDistributionCalculator.Calculate(calcInput);

        var configDto = new DistributionConfigDto(
            config.Id,
            config.BaseMode.ToString(),
            config.DefaultSourcePocketId,
            config.DefaultSourcePocket?.Name,
            config.RemainderTargetPocketId,
            config.RemainderTargetPocket?.Name,
            config.DefaultOwnerRoundingMode.ToString(),
            config.DefaultOwnerRoundingUnit,
            config.IncludePendingPayroll,
            config.WarnCashExceedsAccrual);

        var ruleDtos = rules.Select(r => new DistributionRuleDto(
            r.Id,
            r.Name,
            r.Code,
            r.RuleType.ToString(),
            r.ActionType.ToString(),
            r.Percentage,
            r.FixedAmount,
            r.HeadcountSource.ToString(),
            r.ManualHeadcount,
            r.DefaultSourcePocketId,
            r.DefaultSourcePocket?.Name,
            r.TargetPocketId,
            r.TargetPocket?.Name,
            r.CostCategoryId,
            r.CostCategory?.Name,
            r.RoundingMode.ToString(),
            r.RoundingUnit,
            r.SortOrder,
            r.IsActive)).ToList();

        var ownerDtos = owners.Select(o => new DistributionOwnerDto(
            o.Id,
            o.DisplayName,
            o.ShopUserId,
            o.ShopUser?.User is null ? null : TransactionLedgerService.FormatUserName(o.ShopUser.User),
            o.SharePercent,
            o.DefaultSourcePocketId,
            o.DefaultSourcePocket?.Name,
            o.RoundingMode.ToString(),
            o.RoundingUnit,
            o.SortOrder,
            o.IsActive)).ToList();

        DistributionRunDto? runDto = currentRun is null
            ? null
            : MapRunDto(currentRun, pocketNames, categoryNames);

        return new MonthlyDistributionDto(
            year,
            month,
            report.MonthLabel,
            report.IsClosed,
            effectiveBaseMode.ToString(),
            effectiveManualBase,
            report.Pnl.DistributableBase,
            report.Pnl.AccrualOperatingProfit,
            report.Pnl.IsCashProfitAboveAccrual,
            report.Pnl.CashVsAccrualDelta,
            config.WarnCashExceedsAccrual && report.Pnl.IsCashProfitAboveAccrual,
            activeShopUsersCount,
            activeNonOwnerStaffCount,
            configDto,
            ruleDtos,
            ownerDtos,
            floatPockets,
            runDto,
            preview);
    }

    public static async Task<MonthlyDistributionDto> SaveDraftAsync(
        AppDbContext context,
        PayrollCalculationService payrollService,
        IActivityLogger activityLogger,
        int shopId,
        int year,
        int month,
        SaveDistributionDraftRequest request,
        CancellationToken cancellationToken = default)
    {
        var existingExecuted = await context.FinancialDistributionRuns
            .AnyAsync(r => r.ShopId == shopId && r.Year == year && r.Month == month && r.Status == DistributionRunStatus.Executed, cancellationToken);

        if (existingExecuted)
            throw new InvalidOperationException("An executed distribution run already exists for this month. Void it first before editing a draft.");

        var baseMode = ParseBaseMode(request.BaseMode);
        var overrideMap = BuildOverrideMap(request.Overrides);

        var previewData = await BuildMonthlyDistributionInternalAsync(
            context,
            payrollService,
            shopId,
            year,
            month,
            existingReport: null,
            overrideBaseMode: baseMode,
            overrideManualBase: request.ManualDistributableBaseAmount,
            overrideRemainderPocketId: request.RemainderTargetPocketId,
            inlineOverrides: overrideMap,
            cancellationToken);

        var run = await context.FinancialDistributionRuns
            .Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.ShopId == shopId && r.Year == year && r.Month == month && r.Status == DistributionRunStatus.Draft, cancellationToken);

        var resolvedBaseMode = baseMode ?? Enum.Parse<DistributionBaseMode>(previewData.BaseMode);
        var resolvedRemainderPocketId = request.RemainderTargetPocketId ?? previewData.Config.RemainderTargetPocketId;

        if (run is null)
        {
            run = new FinancialDistributionRun
            {
                ShopId = shopId,
                Year = year,
                Month = month,
                Status = DistributionRunStatus.Draft
            };
            context.FinancialDistributionRuns.Add(run);
        }
        else
        {
            context.FinancialDistributionRunLines.RemoveRange(run.Lines);
            run.Lines.Clear();
        }

        ApplyResultToRun(
            run,
            previewData.Preview,
            resolvedBaseMode,
            request.ManualDistributableBaseAmount,
            previewData.AccrualOperatingProfitReference,
            resolvedRemainderPocketId,
            TrimOrNull(request.Notes));

        foreach (var line in previewData.Preview.Lines)
        {
            run.Lines.Add(new FinancialDistributionRunLine
            {
                ShopId = shopId,
                LineKind = line.LineKind,
                SourceRuleId = line.SourceRuleId,
                OwnerId = line.OwnerId,
                Label = line.Label,
                ComputedAmount = line.ComputedAmount,
                RoundingAdjustment = line.RoundingAdjustment,
                FinalAmount = line.FinalAmount,
                IsOverridden = line.IsOverridden,
                IsSkipped = line.IsSkipped,
                SourcePocketId = line.SourcePocketId,
                TargetPocketId = line.TargetPocketId,
                CostCategoryId = line.CostCategoryId,
                SortOrder = line.SortOrder,
                Notes = line.Notes
            });
        }

        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "FinancialDistributionRun",
            run.Id,
            "ProfitDistributionDraftSaved",
            $"Saved profit distribution draft for {year:D4}-{month:D2} ({run.BaseMode})",
            cancellationToken: cancellationToken);

        return await BuildMonthlyDistributionAsync(context, payrollService, shopId, year, month, null, cancellationToken);
    }

    public static async Task<MonthlyDistributionDto> ExecuteRunAsync(
        AppDbContext context,
        PayrollCalculationService payrollService,
        IActivityLogger activityLogger,
        int shopId,
        int year,
        int month,
        int userId,
        ExecuteDistributionRequest request,
        CancellationToken cancellationToken = default)
    {
        var existingExecuted = await context.FinancialDistributionRuns
            .AnyAsync(r => r.ShopId == shopId && r.Year == year && r.Month == month && r.Status == DistributionRunStatus.Executed, cancellationToken);

        if (existingExecuted)
            throw new InvalidOperationException("This month already has an executed profit distribution run. Void it first before executing again.");

        var shopTz = await TransactionLedgerService.GetShopTimeZoneAsync(context, shopId, cancellationToken);
        var (_, periodEndExclusive) = TransactionLedgerService.ResolveMonthBounds(year, month, shopTz);
        var defaultExecDate = DateTimeOffset.UtcNow < periodEndExclusive
            ? DateTimeOffset.UtcNow
            : periodEndExclusive.AddSeconds(-1);
        var txDate = request.ExecutionDate ?? defaultExecDate;

        var lockError = await TransactionLedgerService.CheckMonthClosedErrorAsync(context, shopId, txDate, cancellationToken);
        if (lockError is not null)
            throw new InvalidOperationException(lockError);

        var baseMode = ParseBaseMode(request.BaseMode);
        var overrideMap = BuildOverrideMap(request.Overrides);

        var previewData = await BuildMonthlyDistributionInternalAsync(
            context,
            payrollService,
            shopId,
            year,
            month,
            existingReport: null,
            overrideBaseMode: baseMode,
            overrideManualBase: request.ManualDistributableBaseAmount,
            overrideRemainderPocketId: request.RemainderTargetPocketId,
            inlineOverrides: overrideMap,
            cancellationToken);

        var resolvedBaseMode = baseMode ?? Enum.Parse<DistributionBaseMode>(previewData.BaseMode);
        var resolvedRemainderPocketId = request.RemainderTargetPocketId ?? previewData.Config.RemainderTargetPocketId;

        // Validate pockets & categories referenced by non-skipped positive ledger-posting lines
        var validPocketIds = await context.FinancialPockets
            .AsNoTracking()
            .Where(p => p.ShopId == shopId && p.ArchivedAt == null)
            .Select(p => p.Id)
            .ToHashSetAsync(cancellationToken);

        var validCategoryIds = await context.CostCategories
            .AsNoTracking()
            .Where(c => c.ShopId == shopId)
            .Select(c => c.Id)
            .ToHashSetAsync(cancellationToken);

        foreach (var line in previewData.Preview.Lines.Where(l => !l.IsSkipped && l.FinalAmount > 0m))
        {
            if (IsLedgerPostedLine(line.LineKind, line.ActionType))
            {
                if (!line.SourcePocketId.HasValue || !validPocketIds.Contains(line.SourcePocketId.Value))
                    throw new InvalidOperationException($"Source account is missing or invalid for '{line.Label}'.");

                if (RequiresTargetPocket(line.LineKind, line.ActionType))
                {
                    if (!line.TargetPocketId.HasValue || !validPocketIds.Contains(line.TargetPocketId.Value))
                        throw new InvalidOperationException($"Target account is missing or invalid for '{line.Label}'.");

                    if (line.SourcePocketId == line.TargetPocketId)
                        throw new InvalidOperationException($"Source and target account cannot be identical for '{line.Label}'.");
                }

                if (line.LineKind == DistributionLineKind.PercentageAllocation &&
                    line.ActionType == DistributionActionType.AllocationExpense &&
                    line.CostCategoryId.HasValue &&
                    !validCategoryIds.Contains(line.CostCategoryId.Value))
                {
                    throw new InvalidOperationException($"Cost category is invalid for '{line.Label}'.");
                }
            }
        }

        await using var dbTx = await context.Database.BeginTransactionAsync(cancellationToken);

        var run = await context.FinancialDistributionRuns
            .Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.ShopId == shopId && r.Year == year && r.Month == month && r.Status == DistributionRunStatus.Draft, cancellationToken);

        if (run is null)
        {
            run = new FinancialDistributionRun
            {
                ShopId = shopId,
                Year = year,
                Month = month
            };
            context.FinancialDistributionRuns.Add(run);
        }
        else
        {
            context.FinancialDistributionRunLines.RemoveRange(run.Lines);
            run.Lines.Clear();
        }

        ApplyResultToRun(
            run,
            previewData.Preview,
            resolvedBaseMode,
            request.ManualDistributableBaseAmount,
            previewData.AccrualOperatingProfitReference,
            resolvedRemainderPocketId,
            TrimOrNull(request.Notes));

        run.Status = DistributionRunStatus.Executed;
        run.ExecutedByUserId = userId;
        run.ExecutedAt = DateTimeOffset.UtcNow;

        await context.SaveChangesAsync(cancellationToken);

        var pocketNames = await context.FinancialPockets
            .AsNoTracking()
            .Where(p => p.ShopId == shopId)
            .ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);

        foreach (var computed in previewData.Preview.Lines)
        {
            var entityLine = new FinancialDistributionRunLine
            {
                ShopId = shopId,
                DistributionRunId = run.Id,
                LineKind = computed.LineKind,
                SourceRuleId = computed.SourceRuleId,
                OwnerId = computed.OwnerId,
                Label = computed.Label,
                ComputedAmount = computed.ComputedAmount,
                RoundingAdjustment = computed.RoundingAdjustment,
                FinalAmount = computed.FinalAmount,
                IsOverridden = computed.IsOverridden,
                IsSkipped = computed.IsSkipped,
                SourcePocketId = computed.SourcePocketId,
                TargetPocketId = computed.TargetPocketId,
                CostCategoryId = computed.CostCategoryId,
                SortOrder = computed.SortOrder,
                Notes = computed.Notes
            };

            if (!computed.IsSkipped && computed.FinalAmount > 0m && IsLedgerPostedLine(computed.LineKind, computed.ActionType))
            {
                if (computed.LineKind == DistributionLineKind.OwnerShare)
                {
                    var txNumber = await TransactionLedgerService.GenerateTransactionNumberAsync(
                        context, shopId, txDate, sequenceOffset: 0, cancellationToken);
                    var ownerTx = new FinancialTransaction
                    {
                        ShopId = shopId,
                        TransactionNumber = txNumber,
                        Type = FinancialTransactionType.OwnerDraw,
                        Direction = FinancialDirection.Out,
                        PocketId = computed.SourcePocketId!.Value,
                        SubtotalAmount = computed.FinalAmount,
                        NetAmount = computed.FinalAmount,
                        Amount = computed.FinalAmount,
                        TransactionDate = txDate,
                        CounterpartyName = computed.Label,
                        Notes = computed.Notes ?? $"Profit distribution {year:D4}-{month:D2}: {computed.Label}",
                        DistributionRunId = run.Id,
                        DistributionOwnerId = computed.OwnerId,
                        CreatedByUserId = userId
                    };
                    context.FinancialTransactions.Add(ownerTx);
                    await context.SaveChangesAsync(cancellationToken);
                    entityLine.GeneratedTransactionId = ownerTx.Id;
                }
                else if (computed.ActionType == DistributionActionType.AllocationExpense)
                {
                    var txNumber = await TransactionLedgerService.GenerateTransactionNumberAsync(
                        context, shopId, txDate, sequenceOffset: 0, cancellationToken);
                    var allocTx = new FinancialTransaction
                    {
                        ShopId = shopId,
                        TransactionNumber = txNumber,
                        Type = FinancialTransactionType.DistributionAllocation,
                        Direction = FinancialDirection.Out,
                        PocketId = computed.SourcePocketId!.Value,
                        CostCategoryId = computed.CostCategoryId,
                        SubtotalAmount = computed.FinalAmount,
                        NetAmount = computed.FinalAmount,
                        Amount = computed.FinalAmount,
                        TransactionDate = txDate,
                        CounterpartyName = computed.Label,
                        Notes = computed.Notes ?? $"Profit distribution allocation {year:D4}-{month:D2}: {computed.Label}",
                        DistributionRunId = run.Id,
                        CreatedByUserId = userId
                    };
                    context.FinancialTransactions.Add(allocTx);
                    await context.SaveChangesAsync(cancellationToken);
                    entityLine.GeneratedTransactionId = allocTx.Id;
                }
                else if (RequiresTargetPocket(computed.LineKind, computed.ActionType))
                {
                    var groupKey = $"DIST-{year:D4}{month:D2}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
                    var outNum = await TransactionLedgerService.GenerateTransactionNumberAsync(
                        context, shopId, txDate, sequenceOffset: 0, cancellationToken);
                    var inNum = await TransactionLedgerService.GenerateTransactionNumberAsync(
                        context, shopId, txDate, sequenceOffset: 1, cancellationToken);

                    var targetName = pocketNames.GetValueOrDefault(computed.TargetPocketId!.Value, "Target");
                    var sourceName = pocketNames.GetValueOrDefault(computed.SourcePocketId!.Value, "Source");

                    var outTx = new FinancialTransaction
                    {
                        ShopId = shopId,
                        TransactionNumber = outNum,
                        Type = FinancialTransactionType.TransferOut,
                        Direction = FinancialDirection.Out,
                        PocketId = computed.SourcePocketId.Value,
                        SubtotalAmount = computed.FinalAmount,
                        NetAmount = computed.FinalAmount,
                        Amount = computed.FinalAmount,
                        TransactionDate = txDate,
                        CounterpartyName = targetName,
                        TransferGroupKey = groupKey,
                        Notes = computed.Notes ?? $"Profit distribution transfer {year:D4}-{month:D2}: {computed.Label}",
                        DistributionRunId = run.Id,
                        CreatedByUserId = userId
                    };
                    var inTx = new FinancialTransaction
                    {
                        ShopId = shopId,
                        TransactionNumber = inNum,
                        Type = FinancialTransactionType.TransferIn,
                        Direction = FinancialDirection.In,
                        PocketId = computed.TargetPocketId.Value,
                        SubtotalAmount = computed.FinalAmount,
                        NetAmount = computed.FinalAmount,
                        Amount = computed.FinalAmount,
                        TransactionDate = txDate,
                        CounterpartyName = sourceName,
                        TransferGroupKey = groupKey,
                        Notes = computed.Notes ?? $"Profit distribution transfer {year:D4}-{month:D2}: {computed.Label}",
                        DistributionRunId = run.Id,
                        CreatedByUserId = userId
                    };

                    context.FinancialTransactions.Add(outTx);
                    context.FinancialTransactions.Add(inTx);
                    await context.SaveChangesAsync(cancellationToken);
                    entityLine.GeneratedTransactionId = outTx.Id;
                    entityLine.TransferGroupKey = groupKey;
                }
            }

            run.Lines.Add(entityLine);
        }

        await context.SaveChangesAsync(cancellationToken);
        await dbTx.CommitAsync(cancellationToken);

        await activityLogger.LogAsync(
            "FinancialDistributionRun",
            run.Id,
            "ProfitDistributionExecuted",
            $"Executed profit distribution for {year:D4}-{month:D2} (Base: {run.DistributableBaseAmount:0.##}, Owner Pool: {run.OwnerPoolAmount:0.##})",
            cancellationToken: cancellationToken);

        return await BuildMonthlyDistributionAsync(context, payrollService, shopId, year, month, null, cancellationToken);
    }

    public static async Task<MonthlyDistributionDto> VoidRunAsync(
        AppDbContext context,
        PayrollCalculationService payrollService,
        IActivityLogger activityLogger,
        int shopId,
        int runId,
        int userId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var run = await context.FinancialDistributionRuns
            .FirstOrDefaultAsync(r => r.ShopId == shopId && r.Id == runId, cancellationToken);

        if (run is null)
            throw new KeyNotFoundException("Distribution run not found.");

        if (run.Status == DistributionRunStatus.Voided)
            throw new InvalidOperationException("Distribution run is already voided.");

        var linkedTxs = await context.FinancialTransactions
            .Where(t => t.ShopId == shopId && t.DistributionRunId == run.Id && !t.IsVoided)
            .ToListAsync(cancellationToken);

        foreach (var tx in linkedTxs)
        {
            var lockError = await TransactionLedgerService.CheckMonthClosedErrorAsync(
                context, shopId, tx.TransactionDate, cancellationToken);
            if (lockError is not null)
                throw new InvalidOperationException(lockError);
        }

        var now = DateTimeOffset.UtcNow;
        foreach (var tx in linkedTxs)
        {
            tx.IsVoided = true;
            tx.VoidedAt = now;
            tx.VoidedByUserId = userId;
            tx.VoidReason = $"Distribution run #{run.Id} voided: {reason}";
        }

        run.Status = DistributionRunStatus.Voided;
        run.VoidedAt = now;
        run.VoidedByUserId = userId;
        run.VoidReason = reason;

        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "FinancialDistributionRun",
            run.Id,
            "ProfitDistributionVoided",
            $"Voided profit distribution run #{run.Id} for {run.Year:D4}-{run.Month:D2}",
            reason,
            cancellationToken: cancellationToken);

        return await BuildMonthlyDistributionAsync(context, payrollService, shopId, run.Year, run.Month, null, cancellationToken);
    }

    private static decimal ResolveDistributableBase(
        DistributionBaseMode mode,
        decimal cashDistributableBase,
        decimal accrualOperatingProfit,
        decimal? manualBase,
        int decimalPlaces)
    {
        var raw = mode switch
        {
            DistributionBaseMode.CashBasis => cashDistributableBase,
            DistributionBaseMode.AccrualOperatingProfit => accrualOperatingProfit,
            DistributionBaseMode.ManualBase => manualBase ?? cashDistributableBase,
            _ => cashDistributableBase
        };
        return FinancialLedgerCalculator.RoundMoney(raw, decimalPlaces);
    }

    private static bool IsLedgerPostedLine(DistributionLineKind kind, DistributionActionType? actionType)
    {
        return kind switch
        {
            DistributionLineKind.OwnerShare => true,
            DistributionLineKind.PercentageAllocation => true,
            DistributionLineKind.FixedSavings => true,
            DistributionLineKind.PerHeadcountSavings => true,
            DistributionLineKind.FloatReplenishment => true,
            DistributionLineKind.PayrollRoundingSweep => true,
            DistributionLineKind.RemainderSweep => true,
            _ => actionType is DistributionActionType.AllocationExpense or DistributionActionType.TransferToPocket
        };
    }

    private static bool RequiresTargetPocket(DistributionLineKind kind, DistributionActionType? actionType)
    {
        if (kind == DistributionLineKind.OwnerShare || kind == DistributionLineKind.PayrollDeduction || kind == DistributionLineKind.CapitalReinvestment)
            return false;

        if (actionType == DistributionActionType.AllocationExpense)
            return false;

        return kind is DistributionLineKind.PercentageAllocation
            or DistributionLineKind.FixedSavings
            or DistributionLineKind.PerHeadcountSavings
            or DistributionLineKind.FloatReplenishment
            or DistributionLineKind.PayrollRoundingSweep
            or DistributionLineKind.RemainderSweep;
    }

    private static void ApplyResultToRun(
        FinancialDistributionRun run,
        DistributionCalculationResult result,
        DistributionBaseMode baseMode,
        decimal? manualBase,
        decimal accrualProfitReference,
        int? remainderTargetPocketId,
        string? notes)
    {
        run.BaseMode = baseMode;
        run.ManualDistributableBaseAmount = baseMode == DistributionBaseMode.ManualBase ? manualBase : null;
        run.DistributableBaseAmount = result.DistributableBaseAmount;
        run.AccrualProfitReference = accrualProfitReference;
        run.TotalAllocations = result.TotalAllocations;
        run.TotalSavingsTransfers = result.TotalSavingsTransfers;
        run.TotalFloatReplenishment = result.TotalFloatReplenishment;
        run.StaffPayrollPaid = result.StaffPayrollPaid;
        run.StaffPayrollPending = result.StaffPayrollPending;
        run.PayrollRoundingSweep = result.PayrollRoundingSweep;
        run.OwnerPoolAmount = result.OwnerPoolAmount;
        run.TotalOwnerDraws = result.TotalOwnerDraws;
        run.RoundingRemainderAmount = result.RoundingRemainderAmount;
        run.RemainderTargetPocketId = remainderTargetPocketId;
        run.CapitalReinvestmentAmount = result.CapitalReinvestmentAmount;
        run.UnallocatedFinalBalance = result.UnallocatedFinalBalance;
        run.Notes = notes;
        run.SnapshotJson = JsonSerializer.Serialize(new
        {
            baseMode = baseMode.ToString(),
            manualBase = run.ManualDistributableBaseAmount,
            result.DistributableBaseAmount,
            accrualProfitReference,
            result.OwnerPoolAmount,
            result.TotalOwnerDraws,
            result.TotalSavingsTransfers,
            result.TotalAllocations,
            result.TotalFloatReplenishment,
            result.UnallocatedFinalBalance,
            lines = result.Lines.Select(l => new
            {
                l.Key,
                kind = l.LineKind.ToString(),
                l.Label,
                l.ComputedAmount,
                l.FinalAmount,
                l.IsOverridden,
                l.IsSkipped
            })
        });
    }

    private static DistributionRunDto MapRunDto(
        FinancialDistributionRun run,
        IReadOnlyDictionary<int, string> pocketNames,
        IReadOnlyDictionary<int, string> categoryNames)
    {
        var lines = run.Lines
            .OrderBy(l => l.SortOrder)
            .ThenBy(l => l.Id)
            .Select(l => new DistributionRunLineDto(
                l.Id,
                ResolveLineKey(l) ?? $"line:{l.Id}",
                l.LineKind.ToString(),
                l.SourceRuleId,
                l.OwnerId,
                l.Label,
                l.ComputedAmount,
                l.RoundingAdjustment,
                l.FinalAmount,
                l.IsOverridden,
                l.IsSkipped,
                l.SourcePocketId,
                l.SourcePocket?.Name ?? (l.SourcePocketId.HasValue ? pocketNames.GetValueOrDefault(l.SourcePocketId.Value) : null),
                l.TargetPocketId,
                l.TargetPocket?.Name ?? (l.TargetPocketId.HasValue ? pocketNames.GetValueOrDefault(l.TargetPocketId.Value) : null),
                l.CostCategoryId,
                l.CostCategory?.Name ?? (l.CostCategoryId.HasValue ? categoryNames.GetValueOrDefault(l.CostCategoryId.Value) : null),
                l.GeneratedTransactionId,
                l.TransferGroupKey,
                l.SortOrder,
                l.Notes))
            .ToList();

        return new DistributionRunDto(
            run.Id,
            run.Year,
            run.Month,
            run.Status.ToString(),
            run.BaseMode.ToString(),
            run.ManualDistributableBaseAmount,
            run.DistributableBaseAmount,
            run.AccrualProfitReference,
            run.TotalAllocations,
            run.TotalSavingsTransfers,
            run.TotalFloatReplenishment,
            run.StaffPayrollPaid,
            run.StaffPayrollPending,
            run.PayrollRoundingSweep,
            run.OwnerPoolAmount,
            run.TotalOwnerDraws,
            run.RoundingRemainderAmount,
            run.RemainderTargetPocketId,
            run.RemainderTargetPocket?.Name ?? (run.RemainderTargetPocketId.HasValue ? pocketNames.GetValueOrDefault(run.RemainderTargetPocketId.Value) : null),
            run.CapitalReinvestmentAmount,
            run.UnallocatedFinalBalance,
            run.Notes,
            run.ExecutedByUser is null ? null : TransactionLedgerService.FormatUserName(run.ExecutedByUser),
            run.ExecutedAt,
            run.VoidedByUser is null ? null : TransactionLedgerService.FormatUserName(run.VoidedByUser),
            run.VoidedAt,
            run.VoidReason,
            run.CreatedAt,
            run.UpdatedAt,
            lines);
    }

    private static string? ResolveLineKey(FinancialDistributionRunLine line)
    {
        if (line.SourceRuleId.HasValue) return ProfitDistributionCalculator.BuildRuleOverrideKey(line.SourceRuleId.Value);
        if (line.OwnerId.HasValue) return ProfitDistributionCalculator.BuildOwnerOverrideKey(line.OwnerId.Value);
        return line.LineKind switch
        {
            DistributionLineKind.PayrollDeduction => ProfitDistributionCalculator.PayrollDeductionKey,
            DistributionLineKind.PayrollRoundingSweep => ProfitDistributionCalculator.PayrollSweepKey,
            DistributionLineKind.RemainderSweep => ProfitDistributionCalculator.RemainderSweepKey,
            DistributionLineKind.CapitalReinvestment => ProfitDistributionCalculator.CapitalReinvestmentKey,
            _ => null
        };
    }

    private static DistributionBaseMode? ParseBaseMode(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return Enum.TryParse<DistributionBaseMode>(raw.Trim(), ignoreCase: true, out var parsed)
            ? parsed
            : throw new InvalidOperationException($"Unsupported distribution base mode '{raw}'.");
    }

    private static IReadOnlyDictionary<string, DistributionLineOverride>? BuildOverrideMap(IReadOnlyList<DistributionLineOverrideInput>? overrides)
    {
        if (overrides is null || overrides.Count == 0)
            return null;

        var dict = new Dictionary<string, DistributionLineOverride>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in overrides)
        {
            if (string.IsNullOrWhiteSpace(item.Key)) continue;
            dict[item.Key.Trim()] = new DistributionLineOverride(
                item.FinalAmount,
                item.IsSkipped,
                item.SourcePocketId,
                item.TargetPocketId,
                item.CostCategoryId,
                TrimOrNull(item.Notes));
        }
        return dict;
    }

    private static string? TrimOrNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
