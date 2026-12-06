using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Servora.Api.Features.Finance;
using Servora.Api.Features.Settings;
using Servora.Api.Infrastructure.Data;

namespace Servora.Api.Features.ServiceTickets;

public sealed record TicketBillingInput(
    decimal WorkItemsSubtotal,
    decimal ConsumedPartsSubtotal,
    decimal DiscountAmount,
    decimal? ExistingTotalAmount,
    bool IsTotalManuallyOverridden,
    bool ForceFormulaWhenZero,
    decimal TotalPayments,
    decimal TotalRefunds,
    PaymentStatus CurrentPaymentStatus,
    decimal TaxableSubtotal = 0m,
    decimal ExemptSubtotal = 0m,
    decimal TaxRatePercent = 0m,
    TaxCalculationMode TaxCalculationMode = TaxCalculationMode.Exclusive,
    int DecimalPlaces = 2);

public sealed record TicketBillingCalculation(
    decimal CalculatedTotalAmount,
    decimal? TotalAmount,
    decimal NetPaid,
    decimal RemainingBalance,
    decimal OverpaidAmount,
    PaymentStatus PaymentStatus,
    decimal TaxAmount = 0m,
    decimal NetAmount = 0m);

public sealed record TicketBillingSnapshot(
    decimal WorkItemsSubtotal,
    decimal ConsumedPartsSubtotal,
    decimal DiscountAmount,
    decimal CalculatedTotalAmount,
    decimal? TotalAmount,
    decimal AmountPaid,
    decimal RemainingBalance,
    decimal OverpaidAmount,
    PaymentStatus PreviousStatus,
    PaymentStatus PaymentStatus,
    bool IsTotalManuallyOverridden,
    decimal TaxableSubtotal = 0m,
    decimal ExemptSubtotal = 0m,
    int? TaxRateId = null,
    string? TaxRateName = null,
    decimal TaxRatePercent = 0m,
    TaxCalculationMode TaxCalculationMode = TaxCalculationMode.Exclusive,
    decimal TaxAmount = 0m,
    decimal NetAmount = 0m);

public static class TicketBillingCalculator
{
    public static decimal RoundMoney(decimal value, int decimalPlaces = 2) =>
        Math.Round(value, Math.Clamp(decimalPlaces, 0, 4), MidpointRounding.AwayFromZero);

    public static decimal ComputeLineTotal(decimal quantity, decimal unitPrice, int decimalPlaces = 2) =>
        RoundMoney(quantity * unitPrice, decimalPlaces);

    public static TicketBillingCalculation Calculate(TicketBillingInput input)
    {
        var decimals = input.DecimalPlaces;
        var discount = Math.Max(0m, RoundMoney(input.DiscountAmount, decimals));
        var rawTotal = RoundMoney(input.WorkItemsSubtotal + input.ConsumedPartsSubtotal, decimals);

        decimal taxable = input.TaxableSubtotal;
        decimal exempt = input.ExemptSubtotal;
        if (taxable == 0m && exempt == 0m && rawTotal > 0m)
        {
            taxable = rawTotal;
        }

        var taxResult = TaxCalculator.CalculateDocumentTax(
            [new TaxLineInput(taxable, false), new TaxLineInput(exempt, true)],
            discount,
            input.TaxRatePercent,
            input.TaxCalculationMode,
            decimals);

        var calculatedTotal = Math.Max(0m, taxResult.GrossAmount);
        var hasFormulaValues = input.WorkItemsSubtotal > 0m || input.ConsumedPartsSubtotal > 0m || discount > 0m;

        decimal? effectiveTotal = input.IsTotalManuallyOverridden
            ? input.ExistingTotalAmount.HasValue ? Math.Max(0m, RoundMoney(input.ExistingTotalAmount.Value, decimals)) : null
            : (hasFormulaValues || input.ForceFormulaWhenZero
                ? calculatedTotal
                : (input.ExistingTotalAmount.HasValue ? Math.Max(0m, RoundMoney(input.ExistingTotalAmount.Value, decimals)) : null));

        decimal resolvedTax = taxResult.TaxAmount;
        decimal resolvedNet = taxResult.NetAmount;
        if (input.IsTotalManuallyOverridden && effectiveTotal.HasValue)
        {
            if (input.TaxRatePercent > 0m)
            {
                var overrideTax = TaxCalculator.CalculateDocumentTax(
                    [new TaxLineInput(effectiveTotal.Value, false)],
                    0m,
                    input.TaxRatePercent,
                    TaxCalculationMode.Inclusive,
                    decimals);
                resolvedTax = overrideTax.TaxAmount;
                resolvedNet = overrideTax.NetAmount;
            }
            else
            {
                resolvedTax = 0m;
                resolvedNet = effectiveTotal.Value;
            }
        }

        var netPaid = Math.Max(0m, RoundMoney(input.TotalPayments - input.TotalRefunds, decimals));
        var remainingBalance = effectiveTotal.HasValue
            ? Math.Max(0m, RoundMoney(effectiveTotal.Value - netPaid, decimals))
            : 0m;
        var overpaidAmount = effectiveTotal.HasValue
            ? Math.Max(0m, RoundMoney(netPaid - effectiveTotal.Value, decimals))
            : 0m;

        var paymentStatus = DerivePaymentStatus(input.CurrentPaymentStatus, effectiveTotal, netPaid);

        return new TicketBillingCalculation(
            calculatedTotal,
            effectiveTotal,
            netPaid,
            remainingBalance,
            overpaidAmount,
            paymentStatus,
            resolvedTax,
            resolvedNet);
    }

    public static PaymentStatus DerivePaymentStatus(PaymentStatus currentStatus, decimal? effectiveTotal, decimal netPaid)
    {
        if (currentStatus == PaymentStatus.Waived)
        {
            return PaymentStatus.Waived;
        }

        if (netPaid <= 0m)
        {
            return PaymentStatus.Unpaid;
        }

        if (effectiveTotal.HasValue && netPaid >= effectiveTotal.Value)
        {
            return PaymentStatus.Paid;
        }

        return PaymentStatus.Partial;
    }
}

public static class TicketBillingService
{
    public static async Task<TicketBillingSnapshot> GetBillingSnapshotAsync(
        AppDbContext context,
        int shopId,
        ServiceTicket ticket,
        CancellationToken cancellationToken = default)
    {
        return await ComputeSnapshotAsync(context, shopId, ticket, forceFormulaWhenZero: false, cancellationToken);
    }

    public static async Task<TicketBillingSnapshot> RecalculateTicketBillingAsync(
        AppDbContext context,
        int shopId,
        ServiceTicket ticket,
        int? actorUserId,
        string? reasonNote = null,
        bool forceFormulaWhenZero = false,
        bool logStatusTransitionHistory = true,
        CancellationToken cancellationToken = default)
    {
        var previousStatus = ticket.PaymentStatus;
        var snapshot = await ComputeSnapshotAsync(context, shopId, ticket, forceFormulaWhenZero, cancellationToken);

        ticket.TotalAmount = snapshot.TotalAmount;
        ticket.AmountPaid = snapshot.AmountPaid;
        ticket.PaymentStatus = snapshot.PaymentStatus;
        ticket.TaxAmount = snapshot.TaxAmount;

        if (logStatusTransitionHistory && previousStatus != snapshot.PaymentStatus)
        {
            var reasonPrefix = string.IsNullOrWhiteSpace(reasonNote) ? string.Empty : $"{reasonNote.Trim()}: ";
            var totalDisplay = snapshot.TotalAmount?.ToString("0.##", CultureInfo.InvariantCulture) ?? "0";
            var paidDisplay = snapshot.AmountPaid.ToString("0.##", CultureInfo.InvariantCulture);

            context.ServiceTicketHistories.Add(new ServiceTicketHistory
            {
                ShopId = shopId,
                ServiceTicketId = ticket.Id,
                ActorUserId = actorUserId,
                EventType = TicketHistoryEventType.PaymentUpdated,
                Reason = string.IsNullOrWhiteSpace(reasonNote) ? null : reasonNote.Trim(),
                Note = $"{reasonPrefix}Payment status changed from {previousStatus} to {snapshot.PaymentStatus} (Total: {totalDisplay}, Paid: {paidDisplay}).",
                IsPublicVisible = false,
                CreatedAt = DateTimeOffset.UtcNow
            });
        }

        return snapshot with { PreviousStatus = previousStatus };
    }

    private static async Task<TicketBillingSnapshot> ComputeSnapshotAsync(
        AppDbContext context,
        int shopId,
        ServiceTicket ticket,
        bool forceFormulaWhenZero,
        CancellationToken cancellationToken)
    {
        var currencyCode = await context.Shops
            .AsNoTracking()
            .Where(s => s.Id == shopId)
            .Select(s => s.CurrencyCode)
            .FirstOrDefaultAsync(cancellationToken);
        var decimalPlaces = CurrencyCountryCatalog.GetDecimalPlaces(currencyCode);

        var approvedWorkItems = await context.ServiceTicketWorkItems
            .AsNoTracking()
            .Where(item => item.ShopId == shopId && item.ServiceTicketId == ticket.Id && item.Status == WorkItemStatus.Approved && !item.IsInternalOnly)
            .Select(item => new { item.Quantity, item.UnitPrice, item.IsTaxExempt })
            .ToListAsync(cancellationToken);

        decimal workItemsSubtotal = 0m;
        decimal taxableTotal = 0m;
        decimal exemptTotal = 0m;

        foreach (var item in approvedWorkItems)
        {
            var lineTotal = TicketBillingCalculator.ComputeLineTotal(item.Quantity, item.UnitPrice, decimalPlaces);
            workItemsSubtotal += lineTotal;
            if (item.IsTaxExempt) exemptTotal += lineTotal;
            else taxableTotal += lineTotal;
        }
        workItemsSubtotal = TicketBillingCalculator.RoundMoney(workItemsSubtotal, decimalPlaces);

        var inventoryUsages = await context.TicketInventoryUsages
            .AsNoTracking()
            .Where(usage => usage.ShopId == shopId && usage.ServiceTicketId == ticket.Id)
            .Select(usage => new
            {
                usage.ConsumedQuantity,
                usage.ReturnedQuantity,
                usage.UnitPriceSnapshot,
                usage.IsTaxExempt,
                CurrentPrice = usage.InventoryItem.FixedSalePrice > 0
                    ? usage.InventoryItem.FixedSalePrice
                    : usage.InventoryItem.SalePrice
            })
            .ToListAsync(cancellationToken);

        decimal consumedPartsSubtotal = 0m;
        foreach (var usage in inventoryUsages)
        {
            var netQuantity = Math.Max(0m, usage.ConsumedQuantity - usage.ReturnedQuantity);
            if (netQuantity <= 0m) continue;
            var unitPrice = usage.UnitPriceSnapshot ?? usage.CurrentPrice;
            var lineTotal = TicketBillingCalculator.ComputeLineTotal(netQuantity, unitPrice, decimalPlaces);
            consumedPartsSubtotal += lineTotal;
            if (usage.IsTaxExempt) exemptTotal += lineTotal;
            else taxableTotal += lineTotal;
        }
        consumedPartsSubtotal = TicketBillingCalculator.RoundMoney(consumedPartsSubtotal, decimalPlaces);
        taxableTotal = TicketBillingCalculator.RoundMoney(taxableTotal, decimalPlaces);
        exemptTotal = TicketBillingCalculator.RoundMoney(exemptTotal, decimalPlaces);

        var ledgerEntries = await context.PaymentRecords
            .AsNoTracking()
            .Where(record => record.ShopId == shopId && record.ServiceTicketId == ticket.Id && !record.IsVoided)
            .Select(record => new { record.EntryType, record.TransactionAmount })
            .ToListAsync(cancellationToken);

        var totalPayments = ledgerEntries
            .Where(entry => entry.EntryType == PaymentEntryType.Payment)
            .Sum(entry => entry.TransactionAmount);
        var totalRefunds = ledgerEntries
            .Where(entry => entry.EntryType == PaymentEntryType.Refund)
            .Sum(entry => entry.TransactionAmount);

        var calculation = TicketBillingCalculator.Calculate(new TicketBillingInput(
            WorkItemsSubtotal: workItemsSubtotal,
            ConsumedPartsSubtotal: consumedPartsSubtotal,
            DiscountAmount: ticket.DiscountAmount,
            ExistingTotalAmount: ticket.TotalAmount,
            IsTotalManuallyOverridden: ticket.IsTotalManuallyOverridden,
            ForceFormulaWhenZero: forceFormulaWhenZero,
            TotalPayments: totalPayments,
            TotalRefunds: totalRefunds,
            CurrentPaymentStatus: ticket.PaymentStatus,
            TaxableSubtotal: taxableTotal,
            ExemptSubtotal: exemptTotal,
            TaxRatePercent: ticket.TaxRatePercent,
            TaxCalculationMode: ticket.TaxCalculationMode,
            DecimalPlaces: decimalPlaces));

        return new TicketBillingSnapshot(
            workItemsSubtotal,
            consumedPartsSubtotal,
            ticket.DiscountAmount,
            calculation.CalculatedTotalAmount,
            calculation.TotalAmount,
            calculation.NetPaid,
            calculation.RemainingBalance,
            calculation.OverpaidAmount,
            ticket.PaymentStatus,
            calculation.PaymentStatus,
            ticket.IsTotalManuallyOverridden,
            taxableTotal,
            exemptTotal,
            ticket.TaxRateId,
            ticket.TaxRateNameSnapshot,
            ticket.TaxRatePercent,
            ticket.TaxCalculationMode,
            calculation.TaxAmount,
            calculation.NetAmount);
    }
}
