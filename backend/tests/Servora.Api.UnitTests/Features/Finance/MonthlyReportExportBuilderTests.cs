using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using FluentAssertions;
using Servora.Api.Features.Finance;
using Servora.Api.Features.Settings;

namespace Servora.Api.UnitTests.Features.Finance;

public class MonthlyReportExportBuilderTests
{
    private static MonthlyFinancialReportDto CreateSampleReport()
    {
        var start = new DateTimeOffset(2026, 4, 1, 0, 0, 0, TimeSpan.Zero);
        var end = start.AddMonths(1);

        return new MonthlyFinancialReportDto(
            Year: 2026,
            Month: 4,
            MonthLabel: "2026-04",
            PeriodStart: start,
            PeriodEndExclusive: end,
            IsClosed: false,
            Closure: null,
            OpeningTotalBalance: 1_000_000m,
            TotalInflows: 500_000m,
            TotalOutflows: 200_000m,
            ClosingTotalBalance: 1_300_000m,
            TotalTransfersIn: 50_000m,
            TotalTransfersOut: 50_000m,
            TransfersBalanced: true,
            LedgerBalanced: true,
            PocketRows:
            [
                new PocketMonthlyReconciliationRowDto(
                    PocketId: 1,
                    PocketName: "Main Cash",
                    PocketType: "Cash",
                    IsActive: true,
                    OpeningBalance: 1_000_000m,
                    TicketSalesIn: 300_000m,
                    StandaloneSalesIn: 150_000m,
                    TransfersIn: 50_000m,
                    TotalInflows: 500_000m,
                    PurchasesOut: 100_000m,
                    CostsOut: 50_000m,
                    PayrollOut: 0m,
                    RefundsOut: 0m,
                    TransfersOut: 50_000m,
                    TotalOutflows: 200_000m,
                    NetChange: 300_000m,
                    ClosingBalance: 1_300_000m,
                    IsBalanced: true)
            ],
            Pnl: new MonthlyPnlSummaryDto(
                TicketSalesRevenue: 270_270m,
                StandaloneSalesRevenue: 135_135m,
                GrossSalesRevenue: 405_405m,
                RefundsTotal: 0m,
                NetRevenue: 405_405m,
                StandaloneSalesCogs: 60_000m,
                PurchasesTotal: 90_090m,
                CostsTotal: 50_000m,
                PayrollPaidTotal: 0m,
                PendingPayrollEstimate: 0m,
                TotalOperatingOutflows: 140_090m,
                NetCashflow: 265_315m,
                NetCashflowAfterPendingPayroll: 265_315m,
                TicketPartsCogs: 40_000m,
                TotalCogs: 100_000m,
                AccrualGrossProfit: 305_405m,
                AccrualOperatingProfit: 255_405m,
                DistributableBase: 265_315m),
            CostsByCategory:
            [
                new CostCategoryMonthlyRowDto(1, "Utilities", 2, 50_000m, false)
            ],
            Distribution: null,
            TaxSummary: new MonthlyTaxSummaryDto(
                OutputTaxCollected: 44_595m,
                OutputTaxRefunded: 0m,
                NetOutputTax: 44_595m,
                InputTaxPaid: 9_910m,
                NetTaxPayable: 34_685m,
                RatesBreakdown:
                [
                    new TaxRateMonthlyRowDto("PPN 11%", 11m, "Sales", 2, 405_405m, 44_595m),
                    new TaxRateMonthlyRowDto("PPN Input 11%", 11m, "Purchase", 1, 90_090m, 9_910m)
                ]));
    }

    [Fact]
    public void FormatCurrency_ShouldRespectCurrencySymbolAndDecimals()
    {
        MonthlyReportExportBuilder.FormatCurrency(125000m, "IDR").Should().Be("Rp 125.000");
        MonthlyReportExportBuilder.FormatCurrency(125.5m, "SGD").Should().Be("S$ 125.50");
        MonthlyReportExportBuilder.FormatCurrency(12.345m, "KWD").Should().Be("د.ك 12.345");
    }

    private static ShopProfileSettings CreateProfile(
        string shopName,
        string countryCode,
        string currencyCode,
        bool taxEnabled,
        string taxLabel,
        string taxRegistrationNumber = "") =>
        new(
            ShopName: shopName,
            PhoneNumber: "",
            WhatsAppNumber: "",
            Email: "",
            Address: "",
            TicketPrefix: "SRV",
            TicketDateFormat: "YYYYMM",
            TicketStartNumber: 1,
            TicketMinDigits: 3,
            CurrencyCode: currencyCode,
            ReceiptFooter: "",
            InventoryDefaultTaxPercent: 0m,
            InventoryRoundingIncrement: 0m,
            InventoryDefaultUnit: "pcs",
            InventoryAllowDecimalQuantity: false,
            InventoryAutoCreateCategoryOnImport: true,
            RequirePhotoEvidenceOnIntake: false,
            ShowPhotoEvidenceOnPublicTracking: false,
            RequireApprovalEstimate: false,
            AllowUnpaidPickupOverride: false,
            OperationalOpenTime: "09:00",
            OperationalCloseTime: "17:00",
            OperationalRequiredWorkingDaysPerWeek: 5,
            OperationalRequiredWorkingDaysPerMonth: 22,
            OperationalDefaultBreakMinutes: 60,
            OperationalTimeZone: "Asia/Jakarta",
            LogoUrl: null,
            UpdatedAt: null,
            InventoryDefaultTaxMode: "Percentage",
            CountryCode: countryCode,
            TaxEnabled: taxEnabled,
            TaxLabel: taxLabel,
            TaxRegistrationNumber: taxRegistrationNumber,
            DefaultTaxCalculationMode: "Exclusive",
            DefaultSalesTaxRateId: null,
            DefaultPurchaseTaxRateId: null);

    [Fact]
    public void BuildCsv_ShouldIncludeUtf8BomCurrencyAndTaxSummary()
    {
        var report = CreateSampleReport();
        var profile = CreateProfile(
            shopName: "Servora Workshop",
            countryCode: "SG",
            currencyCode: "SGD",
            taxEnabled: true,
            taxLabel: "GST",
            taxRegistrationNumber: "M90012345X");

        var bytes = MonthlyReportExportBuilder.BuildCsv(
            report,
            distribution: null,
            profile,
            preparedByName: "Admin User",
            generatedAtLocal: new DateTimeOffset(2026, 4, 30, 18, 0, 0, TimeSpan.FromHours(8)),
            locale: "en");

        // UTF-8 BOM
        bytes.Take(3).Should().Equal(0xEF, 0xBB, 0xBF);
        var text = Encoding.UTF8.GetString(bytes.Skip(3).ToArray());

        text.Should().Contain("SERVORA WORKSHOP");
        text.Should().Contain("GST ID: M90012345X");
        text.Should().Contain("SGD");
        text.Should().Contain("S$");
        text.Should().Contain("TAX SUMMARY");
        text.Should().Contain("Output Tax");
        text.Should().Contain("PPN 11%");
    }

    [Fact]
    public void BuildXlsx_ShouldProduceValidZipArchiveWithWellFormedXmlParts()
    {
        var report = CreateSampleReport();
        var profile = CreateProfile(
            shopName: "Servora Workshop",
            countryCode: "ID",
            currencyCode: "IDR",
            taxEnabled: true,
            taxLabel: "PPN");

        var bytes = MonthlyReportExportBuilder.BuildXlsx(
            report,
            distribution: null,
            profile,
            preparedByName: "Admin User",
            generatedAtLocal: DateTimeOffset.UtcNow,
            locale: "id");

        using var ms = new MemoryStream(bytes);
        using var zip = new ZipArchive(ms, ZipArchiveMode.Read);

        var entryNames = zip.Entries.Select(e => e.FullName).ToList();
        entryNames.Should().Contain("[Content_Types].xml");
        entryNames.Should().Contain("xl/workbook.xml");
        entryNames.Should().Contain("xl/styles.xml");
        entryNames.Should().Contain("xl/worksheets/sheet1.xml");

        foreach (var entry in zip.Entries.Where(e => e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) || e.FullName.EndsWith(".rels", StringComparison.OrdinalIgnoreCase)))
        {
            using var s = entry.Open();
            var doc = XDocument.Load(s);
            doc.Root.Should().NotBeNull();
        }
    }
}
