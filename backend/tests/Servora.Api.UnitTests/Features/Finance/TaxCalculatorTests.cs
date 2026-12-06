using FluentAssertions;
using Servora.Api.Features.Finance;

namespace Servora.Api.UnitTests.Features.Finance;

public class TaxCalculatorTests
{
    [Fact]
    public void CalculateDocumentTax_ExclusiveMode_ShouldAddTaxOnTopOfNet()
    {
        var lines = new[]
        {
            new TaxLineInput(100m, IsTaxExempt: false),
            new TaxLineInput(50m, IsTaxExempt: false)
        };

        var result = TaxCalculator.CalculateDocumentTax(lines, discountAmount: 0m, taxRatePercent: 11m, TaxCalculationMode.Exclusive, decimalPlaces: 2);

        result.SubtotalAmount.Should().Be(150m);
        result.TaxableAmount.Should().Be(150m);
        result.ExemptAmount.Should().Be(0m);
        result.NetAmount.Should().Be(150m);
        result.TaxAmount.Should().Be(16.50m);
        result.GrossAmount.Should().Be(166.50m);
    }

    [Fact]
    public void CalculateDocumentTax_InclusiveMode_ShouldExtractTaxFromGross()
    {
        var lines = new[]
        {
            new TaxLineInput(109m, IsTaxExempt: false)
        };

        var result = TaxCalculator.CalculateDocumentTax(lines, discountAmount: 0m, taxRatePercent: 9m, TaxCalculationMode.Inclusive, decimalPlaces: 2);

        result.GrossAmount.Should().Be(109m);
        result.NetAmount.Should().Be(100m);
        result.TaxAmount.Should().Be(9m);
        result.TaxableAmount.Should().Be(109m);
    }

    [Fact]
    public void CalculateDocumentTax_MixedTaxableAndExemptWithDiscount_ShouldAllocateDiscountProportionally()
    {
        // 200 taxable + 100 exempt = 300 subtotal; 30 discount => 10% off each => 180 taxable, 90 exempt
        var lines = new[]
        {
            new TaxLineInput(200m, IsTaxExempt: false),
            new TaxLineInput(100m, IsTaxExempt: true)
        };

        var result = TaxCalculator.CalculateDocumentTax(lines, discountAmount: 30m, taxRatePercent: 10m, TaxCalculationMode.Exclusive, decimalPlaces: 2);

        result.SubtotalAmount.Should().Be(300m);
        result.TaxableAmount.Should().Be(180m);
        result.ExemptAmount.Should().Be(90m);
        result.NetAmount.Should().Be(270m);
        result.TaxAmount.Should().Be(18m);
        result.GrossAmount.Should().Be(288m);
    }

    [Fact]
    public void CalculateDocumentTax_ZeroDecimalCurrency_ShouldRoundToWholeUnits()
    {
        var lines = new[] { new TaxLineInput(15555m, IsTaxExempt: false) };

        var result = TaxCalculator.CalculateDocumentTax(lines, discountAmount: 0m, taxRatePercent: 11m, TaxCalculationMode.Exclusive, decimalPlaces: 0);

        // 15555 * 0.11 = 1711.05 -> 1711
        result.TaxAmount.Should().Be(1711m);
        result.GrossAmount.Should().Be(17266m);
    }

    [Fact]
    public void CalculateDocumentTax_ThreeDecimalCurrency_ShouldPreserveThreeDecimals()
    {
        var lines = new[] { new TaxLineInput(10.000m, IsTaxExempt: false) };

        var result = TaxCalculator.CalculateDocumentTax(lines, discountAmount: 0m, taxRatePercent: 5.5m, TaxCalculationMode.Exclusive, decimalPlaces: 3);

        result.TaxAmount.Should().Be(0.550m);
        result.GrossAmount.Should().Be(10.550m);
    }
}
