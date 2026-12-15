using FluentAssertions;
using Servora.Api.Features.Settings;

namespace Servora.Api.UnitTests.Features.Finance;

public class CurrencyCountryCatalogTests
{
    [Fact]
    public void Defaults_ShouldBeIndonesiaAndIdr()
    {
        CurrencyCountryCatalog.DefaultCountryCode.Should().Be("ID");
        CurrencyCountryCatalog.DefaultCurrencyCode.Should().Be("IDR");

        var defaultCurrency = CurrencyCountryCatalog.GetCurrency(null);
        defaultCurrency.Code.Should().Be("IDR");
        defaultCurrency.DecimalPlaces.Should().Be(0);

        var defaultCountry = CurrencyCountryCatalog.GetCountry(null);
        defaultCountry.Code.Should().Be("ID");
        defaultCountry.DefaultCurrencyCode.Should().Be("IDR");
        defaultCountry.DefaultTaxLabel.Should().Be("PPN");
    }

    [Fact]
    public void Catalogs_ShouldPinAseanFirst()
    {
        var firstTenCurrencies = CurrencyCountryCatalog.Currencies.Take(10).Select(c => c.Code).ToList();
        firstTenCurrencies.Should().ContainInOrder("IDR", "SGD", "MYR", "THB", "PHP", "VND");

        var firstTenCountries = CurrencyCountryCatalog.Countries.Take(10).Select(c => c.Code).ToList();
        firstTenCountries.Should().ContainInOrder("ID", "SG", "MY", "TH", "PH", "VN");
    }

    [Fact]
    public void DecimalPlacesAndRoundingIncrements_ShouldMatchIso4217Conventions()
    {
        CurrencyCountryCatalog.GetDecimalPlaces("IDR").Should().Be(0);
        CurrencyCountryCatalog.GetDecimalPlaces("JPY").Should().Be(0);
        CurrencyCountryCatalog.GetDecimalPlaces("KRW").Should().Be(0);
        CurrencyCountryCatalog.GetDecimalPlaces("SGD").Should().Be(2);
        CurrencyCountryCatalog.GetDecimalPlaces("USD").Should().Be(2);
        CurrencyCountryCatalog.GetDecimalPlaces("KWD").Should().Be(3);
        CurrencyCountryCatalog.GetDecimalPlaces("BHD").Should().Be(3);

        CurrencyCountryCatalog.GetDefaultRoundingIncrement("IDR").Should().Be(1000m);
        CurrencyCountryCatalog.GetDefaultRoundingIncrement("VND").Should().Be(1000m);
        CurrencyCountryCatalog.GetDefaultRoundingIncrement("JPY").Should().Be(100m);
        CurrencyCountryCatalog.GetDefaultRoundingIncrement("USD").Should().Be(1m);
        CurrencyCountryCatalog.GetDefaultRoundingIncrement("KWD").Should().Be(1m);
    }

    [Fact]
    public void LookupAndExcelFormats_ShouldHandleKnownAndUnknownCodesGracefully()
    {
        CurrencyCountryCatalog.IsSupportedCurrency("sgd").Should().BeTrue();
        CurrencyCountryCatalog.IsSupportedCurrency("ZZZ").Should().BeFalse();

        CurrencyCountryCatalog.IsSupportedCountry("sg").Should().BeTrue();
        CurrencyCountryCatalog.IsSupportedCountry("XX").Should().BeFalse();

        CurrencyCountryCatalog.GetExcelCurrencyFormat("IDR").Should().Contain("Rp");
        CurrencyCountryCatalog.GetExcelCurrencyFormat("USD").Should().Contain("$");
        CurrencyCountryCatalog.GetExcelCurrencyFormat("KWD").Should().Contain("0.000");

        var fallback = CurrencyCountryCatalog.GetCurrency("UNKNOWN");
        fallback.Code.Should().Be("IDR");
    }

    [Theory]
    [InlineData("ID", "IDR", "1000", "11")]
    [InlineData("SG", "SGD", "1", "9")]
    public void GetSetupSettingDefaults_FollowsCurrencyAndCountry(string country, string currency, string rounding, string tax)
    {
        var defaults = CurrencyCountryCatalog.GetSetupSettingDefaults(country, currency);

        defaults[ShopProfileSettingKeys.InventoryRoundingIncrement].Should().Be(rounding);
        defaults[ShopProfileSettingKeys.InventoryDefaultTaxPercent].Should().Be(tax);
    }
}
