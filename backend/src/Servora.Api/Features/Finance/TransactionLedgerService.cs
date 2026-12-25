using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Servora.Api.Features.Assets;
using Servora.Api.Features.Inventory;
using Servora.Api.Features.Payroll;
using Servora.Api.Features.ServiceTickets;
using Servora.Api.Features.Settings;
using Servora.Api.Infrastructure.Data;

namespace Servora.Api.Features.Finance;

public sealed record PocketBalanceDto(
    int Id,
    string Name,
    string PocketType,
    bool AllowForSalesPayments,
    decimal OpeningBalance,
    decimal TotalInflows,
    decimal TotalOutflows,
    decimal CurrentBalance,
    bool IsNegative,
    string? Notes,
    int SortOrder,
    bool IsActive,
    DateTimeOffset? ArchivedAt,
    int TransactionCount,
    string? AccountGroup = null,
    bool IsOperationalFloat = false,
    decimal? TargetFloatBalance = null,
    decimal? FloatDeficit = null,
    decimal? FloatSurplus = null,
    int? DefaultSettlementPocketId = null,
    string? DefaultSettlementPocketName = null,
    decimal? DefaultFeePercent = null,
    decimal? DefaultFixedFee = null);

public sealed record PhysicalAccountGroupDto(
    string AccountGroup,
    int PocketCount,
    IReadOnlyList<int> PocketIds,
    IReadOnlyList<string> PocketNames,
    decimal OpeningBalance,
    decimal TotalInflows,
    decimal TotalOutflows,
    decimal TotalBalance,
    bool IsNegative);

public sealed record BalancesSummaryDto(
    decimal TotalBalance,
    decimal OperatingBalance,
    decimal SavingsBalance,
    int NegativePocketCount,
    IReadOnlyList<PocketBalanceDto> Pockets,
    decimal TotalInflows = 0m,
    decimal TotalOutflows = 0m,
    IReadOnlyList<PhysicalAccountGroupDto>? AccountGroups = null);

public sealed record PocketMonthlyReconciliationRowDto(
    int PocketId,
    string PocketName,
    string PocketType,
    bool IsActive,
    decimal OpeningBalance,
    decimal TicketSalesIn,
    decimal StandaloneSalesIn,
    decimal TransfersIn,
    decimal TotalInflows,
    decimal PurchasesOut,
    decimal CostsOut,
    decimal PayrollOut,
    decimal RefundsOut,
    decimal TransfersOut,
    decimal TotalOutflows,
    decimal NetChange,
    decimal ClosingBalance,
    bool IsBalanced,
    decimal CapitalInjectionsIn = 0m,
    decimal DistributionAllocationsOut = 0m,
    decimal OwnerDrawsOut = 0m);

public sealed record CostCategoryMonthlyRowDto(
    int? CategoryId,
    string CategoryName,
    int TransactionCount,
    decimal TotalAmount,
    bool IsPostProfitAllocation = false);

public sealed record TaxRateMonthlyRowDto(
    string TaxRateName,
    decimal TaxRatePercent,
    string Scope,
    int TransactionCount,
    decimal NetTaxableAmount,
    decimal TaxAmount);

public sealed record MonthlyTaxSummaryDto(
    decimal OutputTaxCollected,
    decimal OutputTaxRefunded,
    decimal NetOutputTax,
    decimal InputTaxPaid,
    decimal NetTaxPayable,
    IReadOnlyList<TaxRateMonthlyRowDto> RatesBreakdown);

public sealed record MonthlyPnlSummaryDto(
    decimal TicketSalesRevenue,
    decimal StandaloneSalesRevenue,
    decimal GrossSalesRevenue,
    decimal RefundsTotal,
    decimal NetRevenue,
    decimal StandaloneSalesCogs,
    decimal PurchasesTotal,
    decimal CostsTotal,
    decimal PayrollPaidTotal,
    decimal PendingPayrollEstimate,
    decimal TotalOperatingOutflows,
    decimal NetCashflow,
    decimal NetCashflowAfterPendingPayroll,
    decimal TicketPartsCogs = 0m,
    decimal TotalCogs = 0m,
    decimal AccrualGrossProfit = 0m,
    decimal AccrualOperatingProfit = 0m,
    decimal DistributableBase = 0m,
    decimal DistributionAllocationsTotal = 0m,
    decimal OwnerDrawsTotal = 0m,
    decimal CapitalInjectionsTotal = 0m,
    bool IsCashProfitAboveAccrual = false,
    decimal CashVsAccrualDelta = 0m);

public sealed record MonthClosureInfoDto(
    int Id,
    int Year,
    int Month,
    string Status,
    decimal OpeningTotalBalance,
    decimal TotalInflows,
    decimal TotalOutflows,
    decimal ClosingTotalBalance,
    string? Notes,
    string ClosedByName,
    DateTimeOffset ClosedAt,
    string? ReopenedByName,
    DateTimeOffset? ReopenedAt,
    string? ReopenReason);

public sealed record MonthlyFinancialReportDto(
    int Year,
    int Month,
    string MonthLabel,
    DateTimeOffset PeriodStart,
    DateTimeOffset PeriodEndExclusive,
    bool IsClosed,
    MonthClosureInfoDto? Closure,
    decimal OpeningTotalBalance,
    decimal TotalInflows,
    decimal TotalOutflows,
    decimal ClosingTotalBalance,
    decimal TotalTransfersIn,
    decimal TotalTransfersOut,
    bool TransfersBalanced,
    bool LedgerBalanced,
    IReadOnlyList<PocketMonthlyReconciliationRowDto> PocketRows,
    MonthlyPnlSummaryDto Pnl,
    IReadOnlyList<CostCategoryMonthlyRowDto> CostsByCategory,
    DistributionSummaryDto? Distribution = null,
    MonthlyTaxSummaryDto? TaxSummary = null);

public sealed record LedgerTxSlice(
    int PocketId,
    FinancialTransactionType Type,
    FinancialDirection Direction,
    decimal Amount,
    DateTimeOffset TransactionDate,
    int? CostCategoryId,
    string? CostCategoryName,
    bool IsPostProfitAllocationCost = false,
    decimal NetAmount = 0m,
    decimal TaxAmount = 0m,
    string? TaxRateNameSnapshot = null,
    decimal TaxRatePercent = 0m);

public static class FinancialLedgerCalculator
{
    public static decimal RoundMoney(decimal value, int decimalPlaces = 2) =>
        Math.Round(value, Math.Clamp(decimalPlaces, 0, 4), MidpointRounding.AwayFromZero);

    public static decimal ComputeWeightedAverageCost(
        decimal existingQuantity,
        decimal existingCostPrice,
        decimal addedQuantity,
        decimal addedUnitCost,
        int decimalPlaces = 2)
    {
        if (addedQuantity <= 0m) return RoundMoney(Math.Max(0m, existingCostPrice), decimalPlaces);
        var safeExistingQty = Math.Max(0m, existingQuantity);
        var safeExistingCost = Math.Max(0m, existingCostPrice);
        var safeAddedCost = Math.Max(0m, addedUnitCost);

        var totalQty = safeExistingQty + addedQuantity;
        if (totalQty <= 0m) return RoundMoney(safeAddedCost, decimalPlaces);

        var weighted = ((safeExistingQty * safeExistingCost) + (addedQuantity * safeAddedCost)) / totalQty;
        return RoundMoney(weighted, decimalPlaces);
    }

    public static decimal ComputeBalanceDelta(FinancialDirection direction, decimal amount, int decimalPlaces = 2)
    {
        var rounded = RoundMoney(amount, decimalPlaces);
        return direction == FinancialDirection.In ? rounded : -rounded;
    }

    public static decimal EstimateSettlementFee(decimal amount, decimal? feePercent, decimal? fixedFee, int decimalPlaces = 2)
    {
        if (amount <= 0m) return 0m;
        var pctFee = feePercent.HasValue && feePercent.Value > 0m
            ? amount * (feePercent.Value / 100m)
            : 0m;
        var flatFee = fixedFee.HasValue && fixedFee.Value > 0m ? fixedFee.Value : 0m;
        return RoundMoney(pctFee + flatFee, decimalPlaces);
    }

    public static (decimal? Deficit, decimal? Surplus) ComputeFloatStatus(
        bool isOperationalFloat,
        decimal? targetFloatBalance,
        decimal currentBalance,
        int decimalPlaces = 2)
    {
        if (!isOperationalFloat || !targetFloatBalance.HasValue)
        {
            return (null, null);
        }

        var target = RoundMoney(targetFloatBalance.Value, decimalPlaces);
        var current = RoundMoney(currentBalance, decimalPlaces);
        return (RoundMoney(Math.Max(0m, target - current), decimalPlaces), RoundMoney(Math.Max(0m, current - target), decimalPlaces));
    }

    public static IReadOnlyList<PhysicalAccountGroupDto> ComputePhysicalAccountGroups(
        IReadOnlyCollection<PocketBalanceDto> activeRows,
        int decimalPlaces = 2)
    {
        return activeRows
            .Where(r => !string.IsNullOrWhiteSpace(r.AccountGroup))
            .GroupBy(r => r.AccountGroup!.Trim(), StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Min(r => r.SortOrder))
            .ThenBy(g => g.First().AccountGroup!.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var ordered = g.OrderBy(r => r.SortOrder).ThenBy(r => r.Name).ToList();
                var totalBalance = RoundMoney(ordered.Sum(r => r.CurrentBalance), decimalPlaces);
                return new PhysicalAccountGroupDto(
                    ordered[0].AccountGroup!.Trim(),
                    ordered.Count,
                    ordered.Select(r => r.Id).ToList(),
                    ordered.Select(r => r.Name).ToList(),
                    RoundMoney(ordered.Sum(r => r.OpeningBalance), decimalPlaces),
                    RoundMoney(ordered.Sum(r => r.TotalInflows), decimalPlaces),
                    RoundMoney(ordered.Sum(r => r.TotalOutflows), decimalPlaces),
                    totalBalance,
                    totalBalance < 0m);
            })
            .ToList();
    }

    public static decimal ComputeTicketPartsCogs(
        IEnumerable<(InventoryMovementType Type, decimal Quantity, decimal? UnitCost, decimal ItemCostPrice)> movements,
        int decimalPlaces = 2)
    {
        decimal consumed = 0m;
        decimal returned = 0m;
        foreach (var m in movements)
        {
            var cost = (m.UnitCost ?? m.ItemCostPrice) * m.Quantity;
            if (m.Type == InventoryMovementType.Consume) consumed += cost;
            else if (m.Type == InventoryMovementType.Return) returned += cost;
        }
        return RoundMoney(Math.Max(0m, consumed - returned), decimalPlaces);
    }

    public static PocketMonthlyReconciliationRowDto ComputePocketMonthlyRow(
        int pocketId,
        string pocketName,
        string pocketType,
        bool isActive,
        decimal initialOpeningBalance,
        IReadOnlyCollection<LedgerTxSlice> priorTransactions,
        IReadOnlyCollection<LedgerTxSlice> monthTransactions,
        int decimalPlaces = 2)
    {
        var priorDelta = priorTransactions.Sum(tx => ComputeBalanceDelta(tx.Direction, tx.Amount, decimalPlaces));
        var openingBalance = RoundMoney(initialOpeningBalance + priorDelta, decimalPlaces);

        var ticketSalesIn = RoundMoney(monthTransactions
            .Where(tx => tx.Direction == FinancialDirection.In && tx.Type == FinancialTransactionType.TicketSale)
            .Sum(tx => tx.Amount), decimalPlaces);
        var standaloneSalesIn = RoundMoney(monthTransactions
            .Where(tx => tx.Direction == FinancialDirection.In && tx.Type == FinancialTransactionType.StandaloneSale)
            .Sum(tx => tx.Amount), decimalPlaces);
        var transfersIn = RoundMoney(monthTransactions
            .Where(tx => tx.Direction == FinancialDirection.In && tx.Type == FinancialTransactionType.TransferIn)
            .Sum(tx => tx.Amount), decimalPlaces);
        var capitalInjectionsIn = RoundMoney(monthTransactions
            .Where(tx => tx.Direction == FinancialDirection.In && tx.Type == FinancialTransactionType.CapitalInjection)
            .Sum(tx => tx.Amount), decimalPlaces);
        var otherIn = RoundMoney(monthTransactions
            .Where(tx => tx.Direction == FinancialDirection.In
                && tx.Type is not FinancialTransactionType.TicketSale
                and not FinancialTransactionType.StandaloneSale
                and not FinancialTransactionType.TransferIn
                and not FinancialTransactionType.CapitalInjection)
            .Sum(tx => tx.Amount), decimalPlaces);

        var totalInflows = RoundMoney(ticketSalesIn + standaloneSalesIn + transfersIn + capitalInjectionsIn + otherIn, decimalPlaces);

        var purchasesOut = RoundMoney(monthTransactions
            .Where(tx => tx.Direction == FinancialDirection.Out && tx.Type == FinancialTransactionType.Purchase)
            .Sum(tx => tx.Amount), decimalPlaces);
        var costsOut = RoundMoney(monthTransactions
            .Where(tx => tx.Direction == FinancialDirection.Out && tx.Type == FinancialTransactionType.Cost)
            .Sum(tx => tx.Amount), decimalPlaces);
        var payrollOut = RoundMoney(monthTransactions
            .Where(tx => tx.Direction == FinancialDirection.Out && tx.Type == FinancialTransactionType.Payroll)
            .Sum(tx => tx.Amount), decimalPlaces);
        var refundsOut = RoundMoney(monthTransactions
            .Where(tx => tx.Direction == FinancialDirection.Out
                && tx.Type is FinancialTransactionType.TicketRefund or FinancialTransactionType.SaleRefund)
            .Sum(tx => tx.Amount), decimalPlaces);
        var transfersOut = RoundMoney(monthTransactions
            .Where(tx => tx.Direction == FinancialDirection.Out && tx.Type == FinancialTransactionType.TransferOut)
            .Sum(tx => tx.Amount), decimalPlaces);
        var distributionAllocationsOut = RoundMoney(monthTransactions
            .Where(tx => tx.Direction == FinancialDirection.Out && tx.Type == FinancialTransactionType.DistributionAllocation)
            .Sum(tx => tx.Amount), decimalPlaces);
        var ownerDrawsOut = RoundMoney(monthTransactions
            .Where(tx => tx.Direction == FinancialDirection.Out && tx.Type == FinancialTransactionType.OwnerDraw)
            .Sum(tx => tx.Amount), decimalPlaces);
        var otherOut = RoundMoney(monthTransactions
            .Where(tx => tx.Direction == FinancialDirection.Out
                && tx.Type is not FinancialTransactionType.Purchase
                and not FinancialTransactionType.Cost
                and not FinancialTransactionType.Payroll
                and not FinancialTransactionType.TicketRefund
                and not FinancialTransactionType.SaleRefund
                and not FinancialTransactionType.TransferOut
                and not FinancialTransactionType.DistributionAllocation
                and not FinancialTransactionType.OwnerDraw)
            .Sum(tx => tx.Amount), decimalPlaces);

        var totalOutflows = RoundMoney(purchasesOut + costsOut + payrollOut + refundsOut + transfersOut + distributionAllocationsOut + ownerDrawsOut + otherOut, decimalPlaces);
        var netChange = RoundMoney(totalInflows - totalOutflows, decimalPlaces);
        var closingBalance = RoundMoney(openingBalance + netChange, decimalPlaces);
        var isBalanced = RoundMoney(openingBalance + totalInflows - totalOutflows, decimalPlaces) == closingBalance;

        return new PocketMonthlyReconciliationRowDto(
            pocketId,
            pocketName,
            pocketType,
            isActive,
            openingBalance,
            ticketSalesIn,
            standaloneSalesIn,
            transfersIn,
            totalInflows,
            purchasesOut,
            costsOut,
            payrollOut,
            refundsOut,
            transfersOut,
            totalOutflows,
            netChange,
            closingBalance,
            isBalanced,
            capitalInjectionsIn,
            distributionAllocationsOut,
            ownerDrawsOut);
    }

    public static (decimal OpeningTotal, decimal TotalInflows, decimal TotalOutflows, decimal ClosingTotal, decimal TransfersIn, decimal TransfersOut, bool TransfersBalanced, bool LedgerBalanced)
        AggregateTotals(IReadOnlyCollection<PocketMonthlyReconciliationRowDto> rows, int decimalPlaces = 2)
    {
        var openingTotal = RoundMoney(rows.Sum(r => r.OpeningBalance), decimalPlaces);
        var totalInflows = RoundMoney(rows.Sum(r => r.TotalInflows), decimalPlaces);
        var totalOutflows = RoundMoney(rows.Sum(r => r.TotalOutflows), decimalPlaces);
        var closingTotal = RoundMoney(rows.Sum(r => r.ClosingBalance), decimalPlaces);
        var transfersIn = RoundMoney(rows.Sum(r => r.TransfersIn), decimalPlaces);
        var transfersOut = RoundMoney(rows.Sum(r => r.TransfersOut), decimalPlaces);
        var transfersBalanced = transfersIn == transfersOut;
        var ledgerBalanced = RoundMoney(openingTotal + totalInflows - totalOutflows, decimalPlaces) == closingTotal && rows.All(r => r.IsBalanced);
        return (openingTotal, totalInflows, totalOutflows, closingTotal, transfersIn, transfersOut, transfersBalanced, ledgerBalanced);
    }
}

public static class TransactionLedgerService
{
    public const string DefaultBankAdminFeeCode = FinanceProvisioningHelper.DefaultBankAdminFeeCode;
    public const string DefaultAssetPurchaseCode = FinanceProvisioningHelper.DefaultAssetPurchaseCode;
    public const string DefaultPostProfitAllocationCode = FinanceProvisioningHelper.DefaultPostProfitAllocationCode;

    public static async Task<TimeZoneInfo> GetShopTimeZoneAsync(
        AppDbContext context,
        int shopId,
        CancellationToken cancellationToken = default)
    {
        var tzSetting = await context.AppSettings
            .AsNoTracking()
            .Where(s => s.ShopId == shopId && s.Key == ShopProfileSettingKeys.OperationalTimeZone)
            .Select(s => s.Value)
            .FirstOrDefaultAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(tzSetting))
        {
            return ShopTimeZoneHelper.ResolveTimeZone(tzSetting);
        }

        var shopTz = await context.Shops
            .AsNoTracking()
            .Where(s => s.Id == shopId)
            .Select(s => s.TimeZone)
            .FirstOrDefaultAsync(cancellationToken);

        return ShopTimeZoneHelper.ResolveTimeZone(shopTz);
    }

    public static async Task<(string CurrencyCode, int DecimalPlaces)> GetShopCurrencyAsync(
        AppDbContext context,
        int shopId,
        CancellationToken cancellationToken = default)
    {
        var currency = await context.Shops
            .AsNoTracking()
            .Where(s => s.Id == shopId)
            .Select(s => s.CurrencyCode)
            .FirstOrDefaultAsync(cancellationToken);

        var meta = CurrencyCountryCatalog.GetCurrency(currency);
        return (meta.Code, meta.DecimalPlaces);
    }

    public static (int Year, int Month) ResolveShopYearMonth(DateTimeOffset timestamp, TimeZoneInfo shopTimeZone)
    {
        var local = TimeZoneInfo.ConvertTime(timestamp, shopTimeZone);
        return (local.Year, local.Month);
    }

    public static (DateTimeOffset Start, DateTimeOffset EndExclusive) ResolveMonthBounds(int year, int month, TimeZoneInfo shopTimeZone)
    {
        var startDate = new DateOnly(year, month, 1);
        var nextMonth = startDate.AddMonths(1);
        var start = ShopTimeZoneHelper.CreateShopDateTimeOffset(startDate, TimeOnly.MinValue, shopTimeZone);
        var endExclusive = ShopTimeZoneHelper.CreateShopDateTimeOffset(nextMonth, TimeOnly.MinValue, shopTimeZone);
        return (start, endExclusive);
    }

    public static async Task<string?> CheckMonthClosedErrorAsync(
        AppDbContext context,
        int shopId,
        DateTimeOffset transactionDate,
        CancellationToken cancellationToken = default)
    {
        var shopTimeZone = await GetShopTimeZoneAsync(context, shopId, cancellationToken);
        var (year, month) = ResolveShopYearMonth(transactionDate, shopTimeZone);

        var isClosed = await context.FinancialMonthClosures
            .AsNoTracking()
            .AnyAsync(c => c.ShopId == shopId && c.Year == year && c.Month == month && c.Status == MonthClosureStatus.Closed, cancellationToken);

        return isClosed
            ? $"The financial period {year:D4}-{month:D2} is closed. Reopen the month before modifying transactions in this period."
            : null;
    }

    public static async Task<string> GenerateTransactionNumberAsync(
        AppDbContext context,
        int shopId,
        DateTimeOffset transactionDate,
        int sequenceOffset = 0,
        CancellationToken cancellationToken = default)
    {
        var shopTimeZone = await GetShopTimeZoneAsync(context, shopId, cancellationToken);
        var (year, month) = ResolveShopYearMonth(transactionDate, shopTimeZone);
        var prefix = $"TXN-{year:D4}{month:D2}-";

        var existingNumbers = await context.FinancialTransactions
            .AsNoTracking()
            .Where(t => t.ShopId == shopId && t.TransactionNumber.StartsWith(prefix))
            .Select(t => t.TransactionNumber)
            .ToListAsync(cancellationToken);

        var localNumbers = context.FinancialTransactions.Local
            .Where(t => t.ShopId == shopId && t.TransactionNumber.StartsWith(prefix))
            .Select(t => t.TransactionNumber);

        var maxSeq = 0;
        foreach (var number in existingNumbers.Concat(localNumbers))
        {
            var suffix = number[prefix.Length..];
            if (int.TryParse(suffix, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) && parsed > maxSeq)
            {
                maxSeq = parsed;
            }
        }

        return $"{prefix}{maxSeq + 1 + sequenceOffset:D4}";
    }

    public static async Task<FinancialPocket?> ResolvePocketForTicketPaymentAsync(
        AppDbContext context,
        int shopId,
        int? requestedPocketId,
        string? methodName,
        CancellationToken cancellationToken = default)
    {
        if (requestedPocketId.HasValue)
        {
            var explicitPocket = await context.FinancialPockets
                .FirstOrDefaultAsync(p => p.Id == requestedPocketId.Value && p.ShopId == shopId && p.IsActive, cancellationToken);
            if (explicitPocket is not null) return explicitPocket;
        }

        var pockets = await context.FinancialPockets
            .Where(p => p.ShopId == shopId && p.IsActive)
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.Id)
            .ToListAsync(cancellationToken);

        if (pockets.Count == 0) return null;

        if (!string.IsNullOrWhiteSpace(methodName))
        {
            var normalized = methodName.Trim();
            var exact = pockets.FirstOrDefault(p => string.Equals(p.Name, normalized, StringComparison.OrdinalIgnoreCase));
            if (exact is not null) return exact;

            if (normalized.Contains("xendit", StringComparison.OrdinalIgnoreCase)
                || normalized.Contains("stripe", StringComparison.OrdinalIgnoreCase)
                || normalized.Contains("qris", StringComparison.OrdinalIgnoreCase)
                || normalized.Contains("paynow", StringComparison.OrdinalIgnoreCase)
                || normalized.Contains("duitnow", StringComparison.OrdinalIgnoreCase)
                || normalized.Contains("promptpay", StringComparison.OrdinalIgnoreCase)
                || normalized.Contains("wallet", StringComparison.OrdinalIgnoreCase)
                || normalized.Contains("digital", StringComparison.OrdinalIgnoreCase))
            {
                var digital = pockets.FirstOrDefault(p => p.PocketType == PocketType.DigitalWallet);
                if (digital is not null) return digital;
            }

            if (normalized.Contains("transfer", StringComparison.OrdinalIgnoreCase)
                || normalized.Contains("bank", StringComparison.OrdinalIgnoreCase)
                || normalized.Contains("card", StringComparison.OrdinalIgnoreCase))
            {
                var bank = pockets.FirstOrDefault(p => p.PocketType == PocketType.Bank || p.Name.Contains("Bank", StringComparison.OrdinalIgnoreCase));
                if (bank is not null) return bank;
            }

            if (normalized.Contains("cash", StringComparison.OrdinalIgnoreCase) || normalized.Contains("tunai", StringComparison.OrdinalIgnoreCase))
            {
                var cash = pockets.FirstOrDefault(p => p.PocketType == PocketType.Cash || p.Name.Contains("Cash", StringComparison.OrdinalIgnoreCase));
                if (cash is not null) return cash;
            }
        }

        return pockets.FirstOrDefault(p => p.AllowForSalesPayments && p.PocketType == PocketType.Cash)
            ?? pockets.FirstOrDefault(p => p.AllowForSalesPayments)
            ?? pockets[0];
    }

    public static async Task<FinancialTransaction?> SyncTicketPaymentAsync(
        AppDbContext context,
        int shopId,
        ServiceTicket ticket,
        PaymentRecord paymentRecord,
        int? actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (paymentRecord.EntryType == PaymentEntryType.BillingUpdate || paymentRecord.TransactionAmount <= 0m)
        {
            return null;
        }

        var pocket = await ResolvePocketForTicketPaymentAsync(context, shopId, paymentRecord.FinancialPocketId, paymentRecord.Method, cancellationToken);
        if (pocket is null)
        {
            return null;
        }

        paymentRecord.FinancialPocketId = pocket.Id;
        if (string.IsNullOrWhiteSpace(paymentRecord.Method))
        {
            paymentRecord.Method = pocket.Name;
        }

        var (_, decimalPlaces) = await GetShopCurrencyAsync(context, shopId, cancellationToken);
        var isPayment = paymentRecord.EntryType == PaymentEntryType.Payment;
        var amount = FinancialLedgerCalculator.RoundMoney(paymentRecord.TransactionAmount, decimalPlaces);

        decimal taxAmount = 0m;
        decimal netAmount = amount;
        if (ticket.TaxAmount > 0m && ticket.TotalAmount.HasValue && ticket.TotalAmount.Value > 0m)
        {
            taxAmount = FinancialLedgerCalculator.RoundMoney(amount * ticket.TaxAmount / ticket.TotalAmount.Value, decimalPlaces);
            taxAmount = Math.Clamp(taxAmount, 0m, amount);
            netAmount = FinancialLedgerCalculator.RoundMoney(amount - taxAmount, decimalPlaces);
        }

        var txNumber = await GenerateTransactionNumberAsync(context, shopId, paymentRecord.RecordedAt, cancellationToken: cancellationToken);

        var customerName = ticket.Customer?.FullName
            ?? await context.Customers.AsNoTracking()
                .Where(c => c.Id == ticket.CustomerId && c.ShopId == shopId)
                .Select(c => c.FullName)
                .FirstOrDefaultAsync(cancellationToken)
            ?? ticket.CustomerNameSnapshot;

        var tx = new FinancialTransaction
        {
            ShopId = shopId,
            TransactionNumber = txNumber,
            Type = isPayment ? FinancialTransactionType.TicketSale : FinancialTransactionType.TicketRefund,
            Direction = isPayment ? FinancialDirection.In : FinancialDirection.Out,
            PocketId = pocket.Id,
            SubtotalAmount = netAmount,
            DiscountAmount = 0m,
            ShippingAmount = 0m,
            TaxRateId = ticket.TaxRateId,
            TaxRateNameSnapshot = ticket.TaxRateNameSnapshot,
            TaxRatePercent = ticket.TaxRatePercent,
            TaxCalculationMode = ticket.TaxCalculationMode,
            TaxAmount = taxAmount,
            NetAmount = netAmount,
            Amount = amount,
            TransactionDate = paymentRecord.RecordedAt,
            ReferenceNumber = paymentRecord.ReferenceNumber ?? ticket.TicketNumber,
            CounterpartyName = customerName,
            Notes = string.IsNullOrWhiteSpace(paymentRecord.Notes)
                ? $"Ticket {ticket.TicketNumber} ({paymentRecord.EntryType})"
                : $"{ticket.TicketNumber}: {paymentRecord.Notes}",
            ServiceTicketId = ticket.Id,
            PaymentRecordId = paymentRecord.Id,
            CustomerId = ticket.CustomerId,
            CreatedByUserId = actorUserId,
            IsVoided = paymentRecord.IsVoided,
            VoidedAt = paymentRecord.VoidedAt,
            VoidedByUserId = paymentRecord.VoidedByUserId,
            VoidReason = paymentRecord.VoidReason
        };

        context.FinancialTransactions.Add(tx);
        return tx;
    }

    public static async Task VoidTicketPaymentTransactionAsync(
        AppDbContext context,
        int shopId,
        int paymentRecordId,
        int actorUserId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var linkedTx = await context.FinancialTransactions
            .FirstOrDefaultAsync(t => t.ShopId == shopId && t.PaymentRecordId == paymentRecordId && !t.IsVoided, cancellationToken);

        if (linkedTx is null) return;

        linkedTx.IsVoided = true;
        linkedTx.VoidedAt = DateTimeOffset.UtcNow;
        linkedTx.VoidedByUserId = actorUserId;
        linkedTx.VoidReason = reason;
    }

    public static async Task<string?> VoidNonTicketPaymentTransactionCoreAsync(
        AppDbContext context,
        int shopId,
        FinancialTransaction tx,
        int actorUserId,
        string reason,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(tx.TransferGroupKey))
        {
            var groupTxs = await context.FinancialTransactions
                .Where(t => t.ShopId == shopId && t.TransferGroupKey == tx.TransferGroupKey && !t.IsVoided)
                .ToListAsync(cancellationToken);

            foreach (var gtx in groupTxs)
            {
                gtx.IsVoided = true;
                gtx.VoidedAt = now;
                gtx.VoidedByUserId = actorUserId;
                gtx.VoidReason = reason;
            }

            return null;
        }

        if (tx.Type == FinancialTransactionType.StandaloneSale && tx.Items.Any(i => i.InventoryItemId.HasValue))
        {
            var itemIds = tx.Items.Where(i => i.InventoryItemId.HasValue).Select(i => i.InventoryItemId!.Value).Distinct().ToList();
            var invMap = await context.InventoryItems
                .Where(i => i.ShopId == shopId && itemIds.Contains(i.Id))
                .ToDictionaryAsync(i => i.Id, cancellationToken);

            foreach (var line in tx.Items.Where(i => i.InventoryItemId.HasValue))
            {
                if (invMap.TryGetValue(line.InventoryItemId!.Value, out var invItem))
                {
                    invItem.OnHandQuantity += line.Quantity;
                    invItem.StockVersion++;
                    context.InventoryMovements.Add(new InventoryMovement
                    {
                        ShopId = shopId,
                        InventoryItemId = invItem.Id,
                        Type = InventoryMovementType.DirectSaleReturn,
                        Quantity = line.Quantity,
                        UnitCost = line.CostPriceSnapshot ?? invItem.CostPrice,
                        Reason = $"Voided Standalone Sale {tx.TransactionNumber}: {reason}",
                        FinancialTransactionId = tx.Id,
                        CreatedAt = now
                    });
                }
            }
        }
        else if (tx.Type == FinancialTransactionType.Purchase && tx.Items.Any(i => i.InventoryItemId.HasValue))
        {
            var itemIds = tx.Items.Where(i => i.InventoryItemId.HasValue).Select(i => i.InventoryItemId!.Value).Distinct().ToList();
            var invMap = await context.InventoryItems
                .Where(i => i.ShopId == shopId && itemIds.Contains(i.Id))
                .ToDictionaryAsync(i => i.Id, cancellationToken);

            foreach (var line in tx.Items.Where(i => i.InventoryItemId.HasValue))
            {
                if (invMap.TryGetValue(line.InventoryItemId!.Value, out var invItem))
                {
                    var available = invItem.OnHandQuantity - invItem.ReservedQuantity;
                    if (available < line.Quantity)
                    {
                        return $"Cannot void purchase {tx.TransactionNumber}: stock for '{invItem.Name}' has already been consumed or reserved (available: {available:0.##}, required to reverse: {line.Quantity:0.##}).";
                    }

                    invItem.OnHandQuantity -= line.Quantity;
                    invItem.StockVersion++;
                    context.InventoryMovements.Add(new InventoryMovement
                    {
                        ShopId = shopId,
                        InventoryItemId = invItem.Id,
                        Type = InventoryMovementType.PurchaseVoidOut,
                        Quantity = line.Quantity,
                        UnitCost = line.UnitPrice,
                        Reason = $"Voided Purchase {tx.TransactionNumber}: {reason}",
                        FinancialTransactionId = tx.Id,
                        CreatedAt = now
                    });
                }
            }
        }
        else if (tx.Type == FinancialTransactionType.Payroll && tx.PayrollPayoutId.HasValue)
        {
            var payout = await context.PayrollPayouts
                .FirstOrDefaultAsync(p => p.Id == tx.PayrollPayoutId.Value && p.ShopId == shopId && !p.IsVoided, cancellationToken);
            if (payout is not null)
            {
                payout.IsVoided = true;
                payout.VoidedAt = now;
                payout.VoidedByUserId = actorUserId;
                payout.VoidReason = reason;
            }
        }

        tx.IsVoided = true;
        tx.VoidedAt = now;
        tx.VoidedByUserId = actorUserId;
        tx.VoidReason = reason;

        return null;
    }

    public static async Task<FinancialTransaction> RecordInventoryStockInPurchaseAsync(
        AppDbContext context,
        int shopId,
        InventoryItem item,
        InventoryMovement movement,
        decimal quantity,
        decimal unitCost,
        int pocketId,
        string? supplierName,
        string? invoiceNumber,
        string? notes,
        int actorUserId,
        TaxRate? taxRate = null,
        TaxCalculationMode taxCalculationMode = TaxCalculationMode.Exclusive,
        CancellationToken cancellationToken = default)
    {
        var (_, decimalPlaces) = await GetShopCurrencyAsync(context, shopId, cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var rawLineTotal = FinancialLedgerCalculator.RoundMoney(quantity * unitCost, decimalPlaces);
        var ratePercent = taxRate?.RatePercent ?? 0m;
        var taxCalc = TaxCalculator.CalculateDocumentTax(
            [new TaxLineInput(rawLineTotal, false)],
            0m,
            ratePercent,
            taxCalculationMode,
            decimalPlaces);
        var txNumber = await GenerateTransactionNumberAsync(context, shopId, now, cancellationToken: cancellationToken);

        var tx = new FinancialTransaction
        {
            ShopId = shopId,
            TransactionNumber = txNumber,
            Type = FinancialTransactionType.Purchase,
            Direction = FinancialDirection.Out,
            PocketId = pocketId,
            SubtotalAmount = taxCalc.SubtotalAmount,
            DiscountAmount = 0m,
            ShippingAmount = 0m,
            TaxRateId = taxRate?.Id,
            TaxRateNameSnapshot = taxRate?.Name,
            TaxRatePercent = ratePercent,
            TaxCalculationMode = taxCalculationMode,
            TaxAmount = taxCalc.TaxAmount,
            NetAmount = taxCalc.NetAmount,
            Amount = taxCalc.GrossAmount,
            TransactionDate = now,
            ReferenceNumber = string.IsNullOrWhiteSpace(invoiceNumber) ? null : invoiceNumber.Trim(),
            CounterpartyName = string.IsNullOrWhiteSpace(supplierName) ? item.SupplierName : supplierName.Trim(),
            Notes = string.IsNullOrWhiteSpace(notes) ? $"Stock in: {item.Name} ({quantity:0.##} {item.Unit})" : notes.Trim(),
            CreatedByUserId = actorUserId
        };

        tx.Items.Add(new FinancialTransactionItem
        {
            ShopId = shopId,
            InventoryItemId = item.Id,
            InventoryMovement = movement,
            Description = $"{item.Sku} - {item.Name}",
            Quantity = quantity,
            UnitPrice = FinancialLedgerCalculator.RoundMoney(unitCost, decimalPlaces),
            LineTotal = rawLineTotal,
            CostPriceSnapshot = FinancialLedgerCalculator.RoundMoney(unitCost, decimalPlaces),
            IsTaxExempt = false,
            TaxAmount = taxCalc.TaxAmount
        });

        context.FinancialTransactions.Add(tx);
        movement.FinancialTransaction = tx;
        return tx;
    }

    public static async Task<FinancialTransaction> RecordAssetPurchaseCostAsync(
        AppDbContext context,
        int shopId,
        Asset asset,
        int pocketId,
        int? costCategoryId,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var (_, decimalPlaces) = await GetShopCurrencyAsync(context, shopId, cancellationToken);
        var resolvedCategoryId = costCategoryId;
        if (!resolvedCategoryId.HasValue)
        {
            resolvedCategoryId = await context.CostCategories
                .AsNoTracking()
                .Where(c => c.ShopId == shopId && c.IsActive && (c.Code == DefaultAssetPurchaseCode || c.Name == "Equipment & Assets" || c.Name == "Asset Purchase"))
                .Select(c => (int?)c.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var txDate = asset.PurchaseDate == default ? DateTimeOffset.UtcNow : asset.PurchaseDate;
        var amount = FinancialLedgerCalculator.RoundMoney(asset.PurchaseCost, decimalPlaces);
        var txNumber = await GenerateTransactionNumberAsync(context, shopId, txDate, cancellationToken: cancellationToken);

        var tx = new FinancialTransaction
        {
            ShopId = shopId,
            TransactionNumber = txNumber,
            Type = FinancialTransactionType.Cost,
            Direction = FinancialDirection.Out,
            PocketId = pocketId,
            CostCategoryId = resolvedCategoryId,
            AssetId = asset.Id,
            SubtotalAmount = amount,
            DiscountAmount = 0m,
            ShippingAmount = 0m,
            TaxAmount = 0m,
            NetAmount = amount,
            Amount = amount,
            TransactionDate = txDate,
            ReferenceNumber = asset.InvoiceNumber ?? asset.AssetTag,
            CounterpartyName = asset.SupplierName,
            Notes = $"Asset purchase: {asset.AssetTag} - {asset.Name}",
            CreatedByUserId = actorUserId
        };

        context.FinancialTransactions.Add(tx);
        return tx;
    }

    public static async Task<decimal> GetCurrentPocketBalanceAsync(
        AppDbContext context,
        int shopId,
        int pocketId,
        CancellationToken cancellationToken = default)
    {
        var (_, decimalPlaces) = await GetShopCurrencyAsync(context, shopId, cancellationToken);
        var opening = await context.FinancialPockets
            .AsNoTracking()
            .Where(p => p.ShopId == shopId && p.Id == pocketId)
            .Select(p => p.OpeningBalance)
            .FirstOrDefaultAsync(cancellationToken);

        var sums = await context.FinancialTransactions
            .AsNoTracking()
            .Where(t => t.ShopId == shopId && t.PocketId == pocketId && !t.IsVoided)
            .GroupBy(t => t.Direction)
            .Select(g => new { Direction = g.Key, Total = g.Sum(x => x.Amount) })
            .ToListAsync(cancellationToken);

        var inflows = sums.Where(s => s.Direction == FinancialDirection.In).Sum(s => s.Total);
        var outflows = sums.Where(s => s.Direction == FinancialDirection.Out).Sum(s => s.Total);
        return FinancialLedgerCalculator.RoundMoney(opening + inflows - outflows, decimalPlaces);
    }

    public static async Task<BalancesSummaryDto> GetPocketBalancesAsync(
        AppDbContext context,
        int shopId,
        bool includeArchived = false,
        DateTimeOffset? fromOffset = null,
        DateTimeOffset? toExclusive = null,
        CancellationToken cancellationToken = default)
    {
        var (_, decimalPlaces) = await GetShopCurrencyAsync(context, shopId, cancellationToken);

        var pocketsQuery = context.FinancialPockets
            .AsNoTracking()
            .Where(p => p.ShopId == shopId);

        if (!includeArchived)
        {
            pocketsQuery = pocketsQuery.Where(p => p.IsActive);
        }

        var pockets = await pocketsQuery
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.Name)
            .ToListAsync(cancellationToken);

        var priorDeltas = new Dictionary<int, decimal>();
        if (fromOffset.HasValue)
        {
            var priorStats = await context.FinancialTransactions
                .AsNoTracking()
                .Where(t => t.ShopId == shopId && !t.IsVoided && t.TransactionDate < fromOffset.Value)
                .GroupBy(t => new { t.PocketId, t.Direction })
                .Select(g => new
                {
                    g.Key.PocketId,
                    g.Key.Direction,
                    Total = g.Sum(x => x.Amount)
                })
                .ToListAsync(cancellationToken);

            foreach (var group in priorStats.GroupBy(s => s.PocketId))
            {
                var priorIn = group.Where(s => s.Direction == FinancialDirection.In).Sum(s => s.Total);
                var priorOut = group.Where(s => s.Direction == FinancialDirection.Out).Sum(s => s.Total);
                priorDeltas[group.Key] = FinancialLedgerCalculator.RoundMoney(priorIn - priorOut, decimalPlaces);
            }
        }

        var periodTxQuery = context.FinancialTransactions
            .AsNoTracking()
            .Where(t => t.ShopId == shopId);

        if (fromOffset.HasValue)
        {
            periodTxQuery = periodTxQuery.Where(t => t.TransactionDate >= fromOffset.Value);
        }

        if (toExclusive.HasValue)
        {
            periodTxQuery = periodTxQuery.Where(t => t.TransactionDate < toExclusive.Value);
        }

        var txStats = await periodTxQuery
            .GroupBy(t => new { t.PocketId, t.Direction, t.IsVoided })
            .Select(g => new
            {
                g.Key.PocketId,
                g.Key.Direction,
                g.Key.IsVoided,
                Total = g.Sum(x => x.Amount),
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

        var pocketNameById = await context.FinancialPockets
            .AsNoTracking()
            .Where(p => p.ShopId == shopId)
            .ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);

        var rows = new List<PocketBalanceDto>(pockets.Count);
        foreach (var p in pockets)
        {
            var openingBalance = FinancialLedgerCalculator.RoundMoney(
                p.OpeningBalance + priorDeltas.GetValueOrDefault(p.Id, 0m), decimalPlaces);
            var pocketStats = txStats.Where(s => s.PocketId == p.Id).ToList();
            var inflows = FinancialLedgerCalculator.RoundMoney(pocketStats.Where(s => !s.IsVoided && s.Direction == FinancialDirection.In).Sum(s => s.Total), decimalPlaces);
            var outflows = FinancialLedgerCalculator.RoundMoney(pocketStats.Where(s => !s.IsVoided && s.Direction == FinancialDirection.Out).Sum(s => s.Total), decimalPlaces);
            var balance = FinancialLedgerCalculator.RoundMoney(openingBalance + inflows - outflows, decimalPlaces);
            var totalTxCount = pocketStats.Sum(s => s.Count);
            var (floatDeficit, floatSurplus) = FinancialLedgerCalculator.ComputeFloatStatus(
                p.IsOperationalFloat,
                p.TargetFloatBalance,
                balance,
                decimalPlaces);
            var settlementPocketName = p.DefaultSettlementPocketId.HasValue
                ? pocketNameById.GetValueOrDefault(p.DefaultSettlementPocketId.Value)
                : null;

            rows.Add(new PocketBalanceDto(
                p.Id,
                p.Name,
                p.PocketType.ToString(),
                p.AllowForSalesPayments,
                openingBalance,
                inflows,
                outflows,
                balance,
                balance < 0m,
                p.Notes,
                p.SortOrder,
                p.IsActive,
                p.ArchivedAt,
                totalTxCount,
                p.AccountGroup,
                p.IsOperationalFloat,
                p.TargetFloatBalance,
                floatDeficit,
                floatSurplus,
                p.DefaultSettlementPocketId,
                settlementPocketName,
                p.DefaultFeePercent,
                p.DefaultFixedFee));
        }

        var activeRows = rows.Where(r => r.IsActive).ToList();
        var totalBalance = FinancialLedgerCalculator.RoundMoney(activeRows.Sum(r => r.CurrentBalance), decimalPlaces);
        var savingsBalance = FinancialLedgerCalculator.RoundMoney(activeRows.Where(r => r.PocketType == PocketType.Savings.ToString()).Sum(r => r.CurrentBalance), decimalPlaces);
        var operatingBalance = FinancialLedgerCalculator.RoundMoney(totalBalance - savingsBalance, decimalPlaces);
        var negativeCount = activeRows.Count(r => r.IsNegative);
        var totalInflows = FinancialLedgerCalculator.RoundMoney(activeRows.Sum(r => r.TotalInflows), decimalPlaces);
        var totalOutflows = FinancialLedgerCalculator.RoundMoney(activeRows.Sum(r => r.TotalOutflows), decimalPlaces);
        var accountGroups = FinancialLedgerCalculator.ComputePhysicalAccountGroups(activeRows, decimalPlaces);

        return new BalancesSummaryDto(totalBalance, operatingBalance, savingsBalance, negativeCount, rows, totalInflows, totalOutflows, accountGroups);
    }

    public static async Task<MonthlyFinancialReportDto> BuildMonthlyReportAsync(
        AppDbContext context,
        PayrollCalculationService payrollService,
        int shopId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var shopTimeZone = await GetShopTimeZoneAsync(context, shopId, cancellationToken);
        var (_, decimalPlaces) = await GetShopCurrencyAsync(context, shopId, cancellationToken);
        var (periodStart, periodEndExclusive) = ResolveMonthBounds(year, month, shopTimeZone);

        var pockets = await context.FinancialPockets
            .AsNoTracking()
            .Where(p => p.ShopId == shopId)
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.Name)
            .ToListAsync(cancellationToken);

        var allUpToEnd = await context.FinancialTransactions
            .AsNoTracking()
            .Include(t => t.CostCategory)
            .Where(t => t.ShopId == shopId && !t.IsVoided && t.TransactionDate < periodEndExclusive)
            .Select(t => new LedgerTxSlice(
                t.PocketId,
                t.Type,
                t.Direction,
                t.Amount,
                t.TransactionDate,
                t.CostCategoryId,
                t.CostCategory != null ? t.CostCategory.Name : null,
                t.CostCategory != null && t.CostCategory.IsPostProfitAllocation,
                t.NetAmount == 0m && t.TaxAmount == 0m ? t.Amount : t.NetAmount,
                t.TaxAmount,
                t.TaxRateNameSnapshot,
                t.TaxRatePercent))
            .ToListAsync(cancellationToken);

        var priorTxs = allUpToEnd.Where(t => t.TransactionDate < periodStart).ToList();
        var monthTxs = allUpToEnd.Where(t => t.TransactionDate >= periodStart).ToList();

        var pocketRows = new List<PocketMonthlyReconciliationRowDto>();
        foreach (var p in pockets)
        {
            var pPrior = priorTxs.Where(t => t.PocketId == p.Id).ToList();
            var pMonth = monthTxs.Where(t => t.PocketId == p.Id).ToList();
            var row = FinancialLedgerCalculator.ComputePocketMonthlyRow(
                p.Id,
                p.Name,
                p.PocketType.ToString(),
                p.IsActive,
                p.OpeningBalance,
                pPrior,
                pMonth,
                decimalPlaces);

            if (p.IsActive || row.OpeningBalance != 0m || row.TotalInflows != 0m || row.TotalOutflows != 0m || row.ClosingBalance != 0m)
            {
                pocketRows.Add(row);
            }
        }

        var totals = FinancialLedgerCalculator.AggregateTotals(pocketRows, decimalPlaces);

        var standaloneCogs = await context.FinancialTransactionItems
            .AsNoTracking()
            .Where(i => i.ShopId == shopId
                && !i.FinancialTransaction.IsVoided
                && i.FinancialTransaction.Type == FinancialTransactionType.StandaloneSale
                && i.FinancialTransaction.TransactionDate >= periodStart
                && i.FinancialTransaction.TransactionDate < periodEndExclusive
                && i.CostPriceSnapshot.HasValue)
            .SumAsync(i => (decimal?)(i.Quantity * i.CostPriceSnapshot!.Value), cancellationToken) ?? 0m;
        standaloneCogs = FinancialLedgerCalculator.RoundMoney(standaloneCogs, decimalPlaces);

        var ticketMovementRows = await context.InventoryMovements
            .AsNoTracking()
            .Where(m => m.ShopId == shopId
                && m.CreatedAt >= periodStart
                && m.CreatedAt < periodEndExclusive
                && (m.Type == InventoryMovementType.Consume || m.Type == InventoryMovementType.Return))
            .Select(m => new
            {
                m.Type,
                m.Quantity,
                m.UnitCost,
                ItemCostPrice = m.InventoryItem.CostPrice
            })
            .ToListAsync(cancellationToken);

        var ticketPartsCogs = FinancialLedgerCalculator.ComputeTicketPartsCogs(
            ticketMovementRows.Select(m => (m.Type, m.Quantity, m.UnitCost, m.ItemCostPrice)),
            decimalPlaces);

        // Tax-Exclusive P&L: revenue, refunds, purchases, and costs use NetAmount (ex-tax)
        var ticketSalesRev = FinancialLedgerCalculator.RoundMoney(
            monthTxs.Where(t => t.Direction == FinancialDirection.In && t.Type == FinancialTransactionType.TicketSale)
                .Sum(t => t.NetAmount),
            decimalPlaces);
        var standaloneSalesRev = FinancialLedgerCalculator.RoundMoney(
            monthTxs.Where(t => t.Direction == FinancialDirection.In && t.Type == FinancialTransactionType.StandaloneSale)
                .Sum(t => t.NetAmount),
            decimalPlaces);
        var grossSalesRev = FinancialLedgerCalculator.RoundMoney(ticketSalesRev + standaloneSalesRev, decimalPlaces);
        var refundsTotal = FinancialLedgerCalculator.RoundMoney(
            monthTxs.Where(t => t.Direction == FinancialDirection.Out && t.Type is FinancialTransactionType.TicketRefund or FinancialTransactionType.SaleRefund)
                .Sum(t => t.NetAmount),
            decimalPlaces);
        var netRevenue = FinancialLedgerCalculator.RoundMoney(grossSalesRev - refundsTotal, decimalPlaces);

        var purchasesTotal = FinancialLedgerCalculator.RoundMoney(
            monthTxs.Where(t => t.Direction == FinancialDirection.Out && t.Type == FinancialTransactionType.Purchase)
                .Sum(t => t.NetAmount),
            decimalPlaces);
        var costsTotal = FinancialLedgerCalculator.RoundMoney(
            monthTxs.Where(t => t.Direction == FinancialDirection.Out && t.Type == FinancialTransactionType.Cost)
                .Sum(t => t.NetAmount),
            decimalPlaces);
        var postProfitCostTotal = FinancialLedgerCalculator.RoundMoney(
            monthTxs.Where(t => t.Type == FinancialTransactionType.Cost && t.Direction == FinancialDirection.Out && t.IsPostProfitAllocationCost)
                .Sum(t => t.NetAmount),
            decimalPlaces);
        var preDistributionCostsTotal = FinancialLedgerCalculator.RoundMoney(costsTotal - postProfitCostTotal, decimalPlaces);
        var payrollPaidTotal = FinancialLedgerCalculator.RoundMoney(pocketRows.Sum(r => r.PayrollOut), decimalPlaces);
        var distributionAllocationsTotal = FinancialLedgerCalculator.RoundMoney(
            pocketRows.Sum(r => r.DistributionAllocationsOut) + postProfitCostTotal,
            decimalPlaces);
        var ownerDrawsTotal = FinancialLedgerCalculator.RoundMoney(pocketRows.Sum(r => r.OwnerDrawsOut), decimalPlaces);
        var capitalInjectionsTotal = FinancialLedgerCalculator.RoundMoney(pocketRows.Sum(r => r.CapitalInjectionsIn), decimalPlaces);

        // Tax Summary (Output Tax vs Input Tax)
        var outputTaxCollected = FinancialLedgerCalculator.RoundMoney(
            monthTxs.Where(t => t.Type is FinancialTransactionType.TicketSale or FinancialTransactionType.StandaloneSale)
                .Sum(t => t.TaxAmount),
            decimalPlaces);
        var outputTaxRefunded = FinancialLedgerCalculator.RoundMoney(
            monthTxs.Where(t => t.Type is FinancialTransactionType.TicketRefund or FinancialTransactionType.SaleRefund)
                .Sum(t => t.TaxAmount),
            decimalPlaces);
        var netOutputTax = FinancialLedgerCalculator.RoundMoney(outputTaxCollected - outputTaxRefunded, decimalPlaces);
        var inputTaxPaid = FinancialLedgerCalculator.RoundMoney(
            monthTxs.Where(t => t.Type is FinancialTransactionType.Purchase or FinancialTransactionType.Cost)
                .Sum(t => t.TaxAmount),
            decimalPlaces);
        var netTaxPayable = FinancialLedgerCalculator.RoundMoney(netOutputTax - inputTaxPaid, decimalPlaces);

        var taxRatesBreakdown = monthTxs
            .Where(t => (t.TaxAmount > 0m || t.TaxRatePercent > 0m)
                && t.Type is FinancialTransactionType.TicketSale
                    or FinancialTransactionType.StandaloneSale
                    or FinancialTransactionType.TicketRefund
                    or FinancialTransactionType.SaleRefund
                    or FinancialTransactionType.Purchase
                    or FinancialTransactionType.Cost)
            .GroupBy(t => new
            {
                Name = string.IsNullOrWhiteSpace(t.TaxRateNameSnapshot) ? $"Tax ({t.TaxRatePercent:0.##}%)" : t.TaxRateNameSnapshot!,
                Percent = t.TaxRatePercent,
                Scope = t.Type is FinancialTransactionType.Purchase or FinancialTransactionType.Cost ? "Purchase" : "Sales"
            })
            .Select(g =>
            {
                var netSum = g.Sum(x => x.Type is FinancialTransactionType.TicketRefund or FinancialTransactionType.SaleRefund ? -x.NetAmount : x.NetAmount);
                var taxSum = g.Sum(x => x.Type is FinancialTransactionType.TicketRefund or FinancialTransactionType.SaleRefund ? -x.TaxAmount : x.TaxAmount);
                return new TaxRateMonthlyRowDto(
                    g.Key.Name,
                    g.Key.Percent,
                    g.Key.Scope,
                    g.Count(),
                    FinancialLedgerCalculator.RoundMoney(netSum, decimalPlaces),
                    FinancialLedgerCalculator.RoundMoney(taxSum, decimalPlaces));
            })
            .OrderBy(r => r.Scope)
            .ThenByDescending(r => r.TaxAmount)
            .ToList();

        var taxSummary = new MonthlyTaxSummaryDto(
            outputTaxCollected,
            outputTaxRefunded,
            netOutputTax,
            inputTaxPaid,
            netTaxPayable,
            taxRatesBreakdown);

        var startDateOnly = new DateOnly(year, month, 1);
        var endDateOnly = startDateOnly.AddMonths(1).AddDays(-1);
        var payrollSummary = await payrollService.CalculateSummaryAsync(
            shopId,
            startDateOnly,
            endDateOnly,
            cycle: "monthly",
            includeFullTime: true,
            cancellationToken: cancellationToken);

        var paidByUser = await context.PayrollPayouts
            .AsNoTracking()
            .Where(p => p.ShopId == shopId && !p.IsVoided && p.PeriodStart <= endDateOnly && p.PeriodEnd >= startDateOnly)
            .GroupBy(p => p.ShopUserId)
            .Select(g => new { ShopUserId = g.Key, Paid = g.Sum(x => x.Amount) })
            .ToDictionaryAsync(x => x.ShopUserId, x => x.Paid, cancellationToken);

        var pendingPayrollEstimate = FinancialLedgerCalculator.RoundMoney(
            payrollSummary.Workers
                .Select(w => Math.Max(0m, w.FinalPayableAmount - paidByUser.GetValueOrDefault(w.ShopUserId, 0m)))
                .Sum(),
            decimalPlaces);

        var totalOperatingOutflows = FinancialLedgerCalculator.RoundMoney(purchasesTotal + preDistributionCostsTotal + payrollPaidTotal, decimalPlaces);
        var netCashflow = FinancialLedgerCalculator.RoundMoney(netRevenue - totalOperatingOutflows, decimalPlaces);
        var netCashflowAfterPendingPayroll = FinancialLedgerCalculator.RoundMoney(netCashflow - pendingPayrollEstimate, decimalPlaces);

        var distributableBase = FinancialLedgerCalculator.RoundMoney(netRevenue - purchasesTotal - preDistributionCostsTotal, decimalPlaces);
        var totalCogs = FinancialLedgerCalculator.RoundMoney(standaloneCogs + ticketPartsCogs, decimalPlaces);
        var accrualGrossProfit = FinancialLedgerCalculator.RoundMoney(netRevenue - totalCogs, decimalPlaces);
        var accrualOperatingProfit = FinancialLedgerCalculator.RoundMoney(accrualGrossProfit - preDistributionCostsTotal - payrollPaidTotal - pendingPayrollEstimate, decimalPlaces);
        var cashProfitAfterPayroll = FinancialLedgerCalculator.RoundMoney(distributableBase - payrollPaidTotal - pendingPayrollEstimate, decimalPlaces);
        var cashVsAccrualDelta = FinancialLedgerCalculator.RoundMoney(cashProfitAfterPayroll - accrualOperatingProfit, decimalPlaces);
        var isCashProfitAboveAccrual = cashProfitAfterPayroll > accrualOperatingProfit;

        var pnl = new MonthlyPnlSummaryDto(
            ticketSalesRev,
            standaloneSalesRev,
            grossSalesRev,
            refundsTotal,
            netRevenue,
            standaloneCogs,
            purchasesTotal,
            costsTotal,
            payrollPaidTotal,
            pendingPayrollEstimate,
            totalOperatingOutflows,
            netCashflow,
            netCashflowAfterPendingPayroll,
            ticketPartsCogs,
            totalCogs,
            accrualGrossProfit,
            accrualOperatingProfit,
            distributableBase,
            distributionAllocationsTotal,
            ownerDrawsTotal,
            capitalInjectionsTotal,
            isCashProfitAboveAccrual,
            cashVsAccrualDelta);

        var costsByCategory = monthTxs
            .Where(t => t.Type == FinancialTransactionType.Cost && t.Direction == FinancialDirection.Out)
            .GroupBy(t => new { t.CostCategoryId, Name = t.CostCategoryName ?? "Uncategorized", t.IsPostProfitAllocationCost })
            .OrderByDescending(g => g.Sum(x => x.NetAmount))
            .ThenBy(g => g.Key.Name)
            .Select(g => new CostCategoryMonthlyRowDto(
                g.Key.CostCategoryId,
                g.Key.Name,
                g.Count(),
                FinancialLedgerCalculator.RoundMoney(g.Sum(x => x.NetAmount), decimalPlaces),
                g.Key.IsPostProfitAllocationCost))
            .ToList();

        var closure = await context.FinancialMonthClosures
            .AsNoTracking()
            .Include(c => c.ClosedByUser)
            .Include(c => c.ReopenedByUser)
            .FirstOrDefaultAsync(c => c.ShopId == shopId && c.Year == year && c.Month == month, cancellationToken);

        var distributionSummary = await ProfitDistributionService.GetMonthlySummaryAsync(
            context, shopId, year, month, cancellationToken);

        MonthClosureInfoDto? closureDto = closure is null
            ? null
            : new MonthClosureInfoDto(
                closure.Id,
                closure.Year,
                closure.Month,
                closure.Status.ToString(),
                closure.OpeningTotalBalance,
                closure.TotalInflows,
                closure.TotalOutflows,
                closure.ClosingTotalBalance,
                closure.Notes,
                FormatUserName(closure.ClosedByUser),
                closure.ClosedAt,
                closure.ReopenedByUser is null ? null : FormatUserName(closure.ReopenedByUser),
                closure.ReopenedAt,
                closure.ReopenReason);

        return new MonthlyFinancialReportDto(
            year,
            month,
            $"{year:D4}-{month:D2}",
            periodStart,
            periodEndExclusive,
            closure?.Status == MonthClosureStatus.Closed,
            closureDto,
            totals.OpeningTotal,
            totals.TotalInflows,
            totals.TotalOutflows,
            totals.ClosingTotal,
            totals.TransfersIn,
            totals.TransfersOut,
            totals.TransfersBalanced,
            totals.LedgerBalanced,
            pocketRows,
            pnl,
            costsByCategory,
            distributionSummary,
            taxSummary);
    }

    public static string FormatUserName(Features.Identity.Users.ApplicationUser? user)
    {
        if (user is null) return "System";
        var name = $"{user.FirstName} {user.LastName}".Trim();
        return string.IsNullOrWhiteSpace(name) ? (user.Email ?? "System") : name;
    }
}
