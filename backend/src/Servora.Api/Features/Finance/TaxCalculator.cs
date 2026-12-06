namespace Servora.Api.Features.Finance;

public sealed record TaxLineInput(decimal LineTotal, bool IsTaxExempt = false);

public sealed record DocumentTaxResult(
    decimal SubtotalAmount,
    decimal TaxableAmount,
    decimal ExemptAmount,
    decimal NetAmount,
    decimal TaxAmount,
    decimal GrossAmount);

public static class TaxCalculator
{
    public static decimal RoundMoney(decimal value, int decimalPlaces = 2)
    {
        var clampedDecimals = Math.Clamp(decimalPlaces, 0, 4);
        return Math.Round(value, clampedDecimals, MidpointRounding.AwayFromZero);
    }

    public static DocumentTaxResult CalculateDocumentTax(
        IEnumerable<TaxLineInput> lines,
        decimal discountAmount,
        decimal taxRatePercent,
        TaxCalculationMode mode,
        int decimalPlaces = 2)
    {
        decimal rawTaxable = 0m;
        decimal rawExempt = 0m;

        foreach (var line in lines)
        {
            var lineTotal = Math.Max(0m, RoundMoney(line.LineTotal, decimalPlaces));
            if (line.IsTaxExempt)
            {
                rawExempt += lineTotal;
            }
            else
            {
                rawTaxable += lineTotal;
            }
        }

        rawTaxable = RoundMoney(rawTaxable, decimalPlaces);
        rawExempt = RoundMoney(rawExempt, decimalPlaces);
        var subtotal = RoundMoney(rawTaxable + rawExempt, decimalPlaces);
        var clampedDiscount = Math.Clamp(RoundMoney(discountAmount, decimalPlaces), 0m, subtotal);

        decimal taxableAfterDiscount;
        decimal exemptAfterDiscount;

        if (subtotal <= 0m || clampedDiscount <= 0m)
        {
            taxableAfterDiscount = rawTaxable;
            exemptAfterDiscount = rawExempt;
        }
        else if (rawExempt <= 0m)
        {
            taxableAfterDiscount = Math.Max(0m, RoundMoney(rawTaxable - clampedDiscount, decimalPlaces));
            exemptAfterDiscount = 0m;
        }
        else if (rawTaxable <= 0m)
        {
            taxableAfterDiscount = 0m;
            exemptAfterDiscount = Math.Max(0m, RoundMoney(rawExempt - clampedDiscount, decimalPlaces));
        }
        else
        {
            var taxableDiscount = RoundMoney(clampedDiscount * (rawTaxable / subtotal), decimalPlaces);
            taxableDiscount = Math.Clamp(taxableDiscount, 0m, rawTaxable);
            var exemptDiscount = Math.Clamp(RoundMoney(clampedDiscount - taxableDiscount, decimalPlaces), 0m, rawExempt);
            // If rounding left unallocated discount on exempt side, absorb into taxable
            var remainingDiscount = RoundMoney(clampedDiscount - taxableDiscount - exemptDiscount, decimalPlaces);
            if (remainingDiscount > 0m)
            {
                taxableDiscount = Math.Clamp(RoundMoney(taxableDiscount + remainingDiscount, decimalPlaces), 0m, rawTaxable);
            }
            taxableAfterDiscount = Math.Max(0m, RoundMoney(rawTaxable - taxableDiscount, decimalPlaces));
            exemptAfterDiscount = Math.Max(0m, RoundMoney(rawExempt - exemptDiscount, decimalPlaces));
        }

        var safeRate = Math.Max(0m, taxRatePercent);
        if (safeRate <= 0m || taxableAfterDiscount <= 0m)
        {
            var total = RoundMoney(taxableAfterDiscount + exemptAfterDiscount, decimalPlaces);
            return new DocumentTaxResult(
                subtotal,
                taxableAfterDiscount,
                exemptAfterDiscount,
                total,
                0m,
                total);
        }

        if (mode == TaxCalculationMode.Inclusive)
        {
            var gross = RoundMoney(taxableAfterDiscount + exemptAfterDiscount, decimalPlaces);
            var tax = RoundMoney(taxableAfterDiscount - (taxableAfterDiscount / (1m + safeRate / 100m)), decimalPlaces);
            var net = RoundMoney(gross - tax, decimalPlaces);
            return new DocumentTaxResult(
                subtotal,
                taxableAfterDiscount,
                exemptAfterDiscount,
                net,
                tax,
                gross);
        }
        else
        {
            var tax = RoundMoney(taxableAfterDiscount * safeRate / 100m, decimalPlaces);
            var net = RoundMoney(taxableAfterDiscount + exemptAfterDiscount, decimalPlaces);
            var gross = RoundMoney(net + tax, decimalPlaces);
            return new DocumentTaxResult(
                subtotal,
                taxableAfterDiscount,
                exemptAfterDiscount,
                net,
                tax,
                gross);
        }
    }
}
