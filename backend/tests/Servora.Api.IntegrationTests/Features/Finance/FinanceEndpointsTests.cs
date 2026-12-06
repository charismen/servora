using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Xml.Linq;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Servora.Api.Features.Customers;
using Servora.Api.Features.Finance;
using Servora.Api.Features.Organizations;
using Servora.Api.Features.Settings;
using Servora.Api.Infrastructure.Data;
using Xunit;

namespace Servora.Api.IntegrationTests.Features.Finance;

[CollectionDefinition(nameof(FinanceEndpointsTests), DisableParallelization = true)]
public sealed class FinanceEndpointsTestCollection;

[Collection(nameof(FinanceEndpointsTests))]
public class FinanceEndpointsTests : IClassFixture<IntegrationTestWebAppFactory>
{
    private readonly IntegrationTestWebAppFactory _factory;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private sealed record CreatedIdDto(int Id);

    public FinanceEndpointsTests(IntegrationTestWebAppFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CurrenciesAndCountries_ShouldReturnIndonesiaDefaultsAndAseanFirst()
    {
        var response = await _client.GetAsync("/api/v1/settings/currencies-countries");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var root = json.RootElement;
        root.GetProperty("defaultCountryCode").GetString().Should().Be("ID");
        root.GetProperty("defaultCurrencyCode").GetString().Should().Be("IDR");

        var currencies = root.GetProperty("currencies").EnumerateArray().Take(4).Select(x => x.GetProperty("code").GetString()).ToList();
        currencies.Should().ContainInOrder("IDR", "SGD", "MYR", "THB");

        var countries = root.GetProperty("countries").EnumerateArray().Take(4).Select(x => x.GetProperty("code").GetString()).ToList();
        countries.Should().ContainInOrder("ID", "SG", "MY", "TH");
    }

    [Fact]
    public async Task TaxRates_CountryPresetsCrudAndShopProfileTaxPersistence_ShouldWorkEndToEnd()
    {
        var originalProfile = await _client.GetFromJsonAsync<ShopProfileSettings>("/api/v1/settings/shop-profile");
        originalProfile.Should().NotBeNull();

        try
        {
            // Apply Singapore presets
            var sgPresets = await _client.PostAsJsonAsync("/api/v1/tax-rates/apply-country-presets",
                new TaxRateEndpoints.ApplyCountryPresetsRequest("SG", ReplaceExisting: true));
            sgPresets.StatusCode.Should().Be(HttpStatusCode.OK);

            var rates = await _client.GetFromJsonAsync<List<TaxRateEndpoints.TaxRateDto>>("/api/v1/tax-rates");
            rates.Should().NotBeNull();
            rates!.Should().Contain(r => r.Name.Contains("GST") && r.RatePercent == 9m);

            // Create custom tax rate
            var createResp = await _client.PostAsJsonAsync("/api/v1/tax-rates",
                new TaxRateEndpoints.UpsertTaxRateRequest("Service Tax Custom", "SVC8", 8m, TaxRateScope.Sales, IsDefault: false, IsActive: true, SortOrder: 10));
            createResp.StatusCode.Should().Be(HttpStatusCode.Created);
            var created = await createResp.Content.ReadFromJsonAsync<TaxRateEndpoints.TaxRateDto>();
            created.Should().NotBeNull();

            // Update custom tax rate
            var updateResp = await _client.PutAsJsonAsync($"/api/v1/tax-rates/{created!.Id}",
                new TaxRateEndpoints.UpsertTaxRateRequest("Service Tax Updated", "SVC9", 9.5m, TaxRateScope.Both, IsDefault: false, IsActive: true, SortOrder: 11));
            updateResp.StatusCode.Should().Be(HttpStatusCode.OK);

            // Persist tax + country/currency fields on ShopProfileSettings
            var latestProfile = await _client.GetFromJsonAsync<ShopProfileSettings>("/api/v1/settings/shop-profile");
            var putProfile = await _client.PutAsJsonAsync("/api/v1/settings/shop-profile", latestProfile! with
            {
                CountryCode = "SG",
                CurrencyCode = "SGD",
                TaxEnabled = true,
                TaxLabel = "GST",
                TaxRegistrationNumber = "M90099999X",
                DefaultTaxCalculationMode = "Inclusive",
                DefaultSalesTaxRateId = created.Id,
                DefaultPurchaseTaxRateId = created.Id
            });
            putProfile.StatusCode.Should().Be(HttpStatusCode.OK);

            var verifiedProfile = await _client.GetFromJsonAsync<ShopProfileSettings>("/api/v1/settings/shop-profile");
            verifiedProfile!.CountryCode.Should().Be("SG");
            verifiedProfile.CurrencyCode.Should().Be("SGD");
            verifiedProfile.TaxEnabled.Should().BeTrue();
            verifiedProfile.TaxLabel.Should().Be("GST");
            verifiedProfile.TaxRegistrationNumber.Should().Be("M90099999X");
            verifiedProfile.DefaultTaxCalculationMode.Should().Be("Inclusive");
            verifiedProfile.DefaultSalesTaxRateId.Should().Be(created.Id);

            // Delete custom tax rate (since referenced by default profile, first clear or deactivate, or assert clean delete when unreferenced)
            await _client.PutAsJsonAsync("/api/v1/settings/shop-profile", verifiedProfile with
            {
                DefaultSalesTaxRateId = null,
                DefaultPurchaseTaxRateId = null
            });
            var delResp = await _client.DeleteAsync($"/api/v1/tax-rates/{created.Id}");
            delResp.StatusCode.Should().Be(HttpStatusCode.OK);

            // Switch back to ID presets
            var idPresets = await _client.PostAsJsonAsync("/api/v1/tax-rates/apply-country-presets",
                new TaxRateEndpoints.ApplyCountryPresetsRequest("ID", ReplaceExisting: true));
            idPresets.StatusCode.Should().Be(HttpStatusCode.OK);
        }
        finally
        {
            var currentLatest = await _client.GetFromJsonAsync<ShopProfileSettings>("/api/v1/settings/shop-profile");
            if (currentLatest is not null && originalProfile is not null)
            {
                await _client.PutAsJsonAsync("/api/v1/settings/shop-profile", originalProfile with { UpdatedAt = currentLatest.UpdatedAt });
            }
        }
    }

    [Fact]
    public async Task PocketsAndCostCategories_CrudArchiveRestoreAndBalances_ShouldWork()
    {
        var pocketName = $"Vault-{Guid.NewGuid():N}"[..20];
        var createPocket = await _client.PostAsJsonAsync("/api/v1/finance/pockets",
            new FinanceEndpoints.CreatePocketRequest(
                pocketName,
                "DigitalWallet",
                AllowForSalesPayments: true,
                OpeningBalance: 50_000m,
                Notes: "Test wallet",
                SortOrder: 50,
                AccountGroup: "Primary E-Wallet",
                IsOperationalFloat: true,
                TargetFloatBalance: 100_000m));
        createPocket.StatusCode.Should().Be(HttpStatusCode.Created);
        var pocketCreated = await createPocket.Content.ReadFromJsonAsync<CreatedIdDto>(JsonOpts);
        pocketCreated.Should().NotBeNull();

        var allPockets = await _client.GetFromJsonAsync<List<FinanceEndpoints.PocketLookupDto>>("/api/v1/finance/pockets", JsonOpts);
        var pocket = allPockets!.Single(p => p.Id == pocketCreated!.Id);
        pocket.Name.Should().Be(pocketName);
        pocket.IsOperationalFloat.Should().BeTrue();
        pocket.FloatDeficit.Should().Be(50_000m);

        var updatePocket = await _client.PutAsJsonAsync($"/api/v1/finance/pockets/{pocket.Id}",
            new FinanceEndpoints.UpdatePocketRequest(
                pocket.Name + " Edited",
                "Bank",
                AllowForSalesPayments: true,
                OpeningBalance: 60_000m,
                Notes: "Updated",
                SortOrder: 51,
                IsActive: true,
                AccountGroup: "Primary E-Wallet",
                IsOperationalFloat: true,
                TargetFloatBalance: 100_000m));
        updatePocket.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Cost category CRUD
        var catName = $"Ops-{Guid.NewGuid():N}"[..16];
        var createCat = await _client.PostAsJsonAsync("/api/v1/finance/cost-categories",
            new FinanceEndpoints.CreateCostCategoryRequest(catName, null, "Test expense", 99, IsPostProfitAllocation: false));
        createCat.StatusCode.Should().Be(HttpStatusCode.Created);
        var catCreated = await createCat.Content.ReadFromJsonAsync<CreatedIdDto>(JsonOpts);
        catCreated.Should().NotBeNull();

        var updateCat = await _client.PutAsJsonAsync($"/api/v1/finance/cost-categories/{catCreated!.Id}",
            new FinanceEndpoints.UpdateCostCategoryRequest(catName + " V2", null, "Updated", 100, IsActive: true, IsPostProfitAllocation: true));
        updateCat.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Record a small cost on the pocket so deleting archives it and /restore recovers it
        var costResp = await _client.PostAsJsonAsync("/api/v1/finance/costs",
            new FinanceEndpoints.CreateCostRequest(pocket.Id, catCreated.Id, 5_000m, new DateTimeOffset(2025, 1, 5, 10, 0, 0, TimeSpan.FromHours(7)), "Bank Fee", "FEE-1", "Test archive", null));
        costResp.StatusCode.Should().Be(HttpStatusCode.Created);

        var archiveResp = await _client.DeleteAsync($"/api/v1/finance/pockets/{pocket.Id}");
        archiveResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var restoreResp = await _client.PostAsync($"/api/v1/finance/pockets/{pocket.Id}/restore", null);
        restoreResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Deleting an unused cost category should succeed cleanly
        var unusedCatResp = await _client.PostAsJsonAsync("/api/v1/finance/cost-categories",
            new FinanceEndpoints.CreateCostCategoryRequest($"Unused-{Guid.NewGuid():N}"[..16], null, "Temp", 101));
        unusedCatResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var unusedCat = await unusedCatResp.Content.ReadFromJsonAsync<CreatedIdDto>(JsonOpts);
        var delCat = await _client.DeleteAsync($"/api/v1/finance/cost-categories/{unusedCat!.Id}");
        delCat.StatusCode.Should().Be(HttpStatusCode.OK);

        // Balances summary
        var balances = await _client.GetFromJsonAsync<BalancesSummaryDto>("/api/v1/finance/balances", JsonOpts);
        balances.Should().NotBeNull();
        balances!.Pockets.Should().Contain(p => p.Id == pocket.Id);
    }

    [Fact]
    public async Task SalesAndPurchasesWithTaxAndExemptLines_ShouldComputeReceiptReportPnlAndTaxSummary()
    {
        var pockets = await _client.GetFromJsonAsync<List<FinanceEndpoints.PocketLookupDto>>("/api/v1/finance/pockets?activeOnly=true");
        var salesPocket = pockets!.First(p => p.AllowForSalesPayments);

        // Create a 10% Tax Rate for deterministic verification
        var taxResp = await _client.PostAsJsonAsync("/api/v1/tax-rates",
            new TaxRateEndpoints.UpsertTaxRateRequest($"VAT-10-{Guid.NewGuid():N}"[..16], null, 10m, TaxRateScope.Both, IsDefault: false, IsActive: true, SortOrder: 20));
        taxResp.EnsureSuccessStatusCode();
        var taxRate = await taxResp.Content.ReadFromJsonAsync<TaxRateEndpoints.TaxRateDto>();

        var txDate = new DateTimeOffset(2025, 1, 15, 10, 0, 0, TimeSpan.FromHours(7));

        // 1. Standalone Sale (Exclusive 10% on 100,000 taxable + 50,000 tax-exempt = 150,000 net + 10,000 tax = 160,000 cash)
        var saleResp = await _client.PostAsJsonAsync("/api/v1/finance/sales",
            new FinanceEndpoints.CreateStandaloneSaleRequest(
                salesPocket.Id,
                CustomerId: null,
                CustomerName: "Walk-in Buyer",
                DiscountAmount: 0m,
                TransactionDate: txDate,
                ReferenceNumber: "INV-TAX-1",
                Notes: "Mixed taxable & exempt",
                Items:
                [
                    new FinanceEndpoints.SaleLineRequest(null, "Taxable Charger", 1m, 100_000m, IsTaxExempt: false),
                    new FinanceEndpoints.SaleLineRequest(null, "Exempt Voucher", 1m, 50_000m, IsTaxExempt: true)
                ],
                TaxRateId: taxRate!.Id,
                TaxCalculationMode: "Exclusive"));
        saleResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var saleDetail = await saleResp.Content.ReadFromJsonAsync<FinanceEndpoints.TransactionDetailDto>();
        saleDetail.Should().NotBeNull();
        saleDetail!.NetAmount.Should().Be(150_000m);
        saleDetail.TaxAmount.Should().Be(10_000m);
        saleDetail.Amount.Should().Be(160_000m);

        // Verify Sale Receipt DTO
        var receipt = await _client.GetFromJsonAsync<FinanceEndpoints.SaleReceiptDto>($"/api/v1/finance/{saleDetail.Id}/receipt");
        receipt.Should().NotBeNull();
        receipt!.TaxAmount.Should().Be(10_000m);
        receipt.NetAmount.Should().Be(150_000m);
        receipt.TotalAmount.Should().Be(160_000m);

        // 2. Purchase (Inclusive 10% on 55,000 = 50,000 net + 5,000 input tax)
        var purchaseResp = await _client.PostAsJsonAsync("/api/v1/finance/purchases",
            new FinanceEndpoints.CreatePurchaseRequest(
                salesPocket.Id,
                SupplierName: "Parts Vendor",
                InvoiceNumber: "PO-TAX-1",
                DiscountAmount: 0m,
                ShippingAmount: 0m,
                TransactionDate: txDate,
                Notes: "Inclusive purchase",
                Items:
                [
                    new FinanceEndpoints.PurchaseLineRequest(null, "Taxable Spare", 1m, 55_000m, UpdateCostPrice: false, IsTaxExempt: false)
                ],
                TaxRateId: taxRate.Id,
                TaxCalculationMode: "Inclusive"));
        purchaseResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var purchaseDetail = await purchaseResp.Content.ReadFromJsonAsync<FinanceEndpoints.TransactionDetailDto>();
        purchaseDetail!.NetAmount.Should().Be(50_000m);
        purchaseDetail.TaxAmount.Should().Be(5_000m);
        purchaseDetail.Amount.Should().Be(55_000m);

        // 3. Verify Monthly Report P&L uses tax-exclusive NetAmount, pocket row uses cash Amount, TaxSummary tracks Output & Input
        var report = await _client.GetFromJsonAsync<MonthlyFinancialReportDto>("/api/v1/finance/reports/monthly?year=2025&month=1");
        report.Should().NotBeNull();
        report!.Pnl.StandaloneSalesRevenue.Should().BeGreaterThanOrEqualTo(150_000m);
        report.Pnl.PurchasesTotal.Should().BeGreaterThanOrEqualTo(50_000m);
        report.TaxSummary.Should().NotBeNull();
        report.TaxSummary!.OutputTaxCollected.Should().BeGreaterThanOrEqualTo(10_000m);
        report.TaxSummary.InputTaxPaid.Should().BeGreaterThanOrEqualTo(5_000m);
        report.TaxSummary.NetTaxPayable.Should().Be(
            report.TaxSummary.NetOutputTax - report.TaxSummary.InputTaxPaid);
    }

    [Fact]
    public async Task TransferReconcileVoidAndMonthCloseReopenLock_ShouldEnforceAccountingIntegrity()
    {
        var pockets = await _client.GetFromJsonAsync<List<FinanceEndpoints.PocketLookupDto>>("/api/v1/finance/pockets?activeOnly=true");
        var fromPocket = pockets![0];
        var toPocket = pockets[1];
        var txDate = new DateTimeOffset(2025, 2, 10, 12, 0, 0, TimeSpan.FromHours(7));

        // Transfer with admin fee
        var transferResp = await _client.PostAsJsonAsync("/api/v1/finance/transfers",
            new FinanceEndpoints.CreateTransferRequest(fromPocket.Id, toPocket.Id, 200_000m, 2_500m, txDate, "TRF-1", "Test transfer"));
        transferResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var transfer = await transferResp.Content.ReadFromJsonAsync<FinanceEndpoints.TransferResultDto>();
        transfer.Should().NotBeNull();
        transfer!.FeeTransaction.Should().NotBeNull();

        // Single reconcile & batch reconcile
        var recOne = await _client.PatchAsJsonAsync($"/api/v1/finance/{transfer.OutTransaction.Id}/reconcile",
            new FinanceEndpoints.ReconcileTransactionRequest(true, "BANK-REF-1"));
        recOne.StatusCode.Should().Be(HttpStatusCode.OK);

        var recBatch = await _client.PostAsJsonAsync("/api/v1/finance/reconcile-batch",
            new FinanceEndpoints.BatchReconcileRequest([transfer.InTransaction.Id, transfer.FeeTransaction!.Id], true, "BANK-BATCH-1"));
        recBatch.StatusCode.Should().Be(HttpStatusCode.OK);

        // Create and void a cost transaction
        var categories = await _client.GetFromJsonAsync<List<FinanceEndpoints.CostCategoryDto>>("/api/v1/finance/cost-categories");
        var costResp = await _client.PostAsJsonAsync("/api/v1/finance/costs",
            new FinanceEndpoints.CreateCostRequest(fromPocket.Id, categories![0].Id, 30_000m, txDate, "Utility Co", "COST-1", "Feb bill", null));
        costResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var cost = await costResp.Content.ReadFromJsonAsync<FinanceEndpoints.TransactionDetailDto>();

        var voidResp = await _client.PostAsJsonAsync($"/api/v1/finance/{cost!.Id}/void",
            new FinanceEndpoints.VoidTransactionRequest("Entered wrong bill"));
        voidResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Close month 2025-02 -> blocks new backdated postings
        var closeResp = await _client.PostAsJsonAsync("/api/v1/finance/months/2025/2/close",
            new FinanceEndpoints.CloseMonthRequest("Closing Feb 2025"));
        closeResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var blockedCost = await _client.PostAsJsonAsync("/api/v1/finance/costs",
            new FinanceEndpoints.CreateCostRequest(fromPocket.Id, categories[0].Id, 10_000m, txDate, "Blocked Co", "COST-2", "Should fail", null));
        blockedCost.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Reopen month 2025-02 -> allows posting again
        var reopenResp = await _client.PostAsJsonAsync("/api/v1/finance/months/2025/2/reopen",
            new FinanceEndpoints.ReopenMonthRequest("Need late adjustment"));
        reopenResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var unblockedCost = await _client.PostAsJsonAsync("/api/v1/finance/costs",
            new FinanceEndpoints.CreateCostRequest(fromPocket.Id, categories[0].Id, 10_000m, txDate, "Allowed Co", "COST-3", "After reopen", null));
        unblockedCost.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task SetupTemplatesFeatureConfigProfitDistributionAndExports_ShouldWorkEndToEnd()
    {
        // Feature config update (enable all finance modules)
        var featureResp = await _client.PutAsJsonAsync("/api/v1/finance/feature-config",
            new FinanceEndpoints.UpdateFinanceFeatureConfigRequest(
                EnableFinance: true,
                EnableStandaloneSales: true,
                EnableOperationalFloats: true,
                EnableExternalReconciliation: true,
                EnableMonthEndClose: true,
                EnableProfitDistribution: true));
        featureResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Apply partnership_profit_split template
        var applyTemplate = await _client.PostAsJsonAsync("/api/v1/finance/setup-templates/apply",
            new FinanceEndpoints.ApplySetupTemplateRequest("partnership_profit_split"));
        applyTemplate.StatusCode.Should().Be(HttpStatusCode.OK);

        var pockets = await _client.GetFromJsonAsync<List<FinanceEndpoints.PocketLookupDto>>("/api/v1/finance/pockets?activeOnly=true");
        var sourcePocket = pockets![0];
        var reservePocket = pockets.Last();

        // Seed revenue in 2025-03 for profit distribution
        var marchDate = new DateTimeOffset(2025, 3, 15, 10, 0, 0, TimeSpan.FromHours(7));
        var saleResp = await _client.PostAsJsonAsync("/api/v1/finance/sales",
            new FinanceEndpoints.CreateStandaloneSaleRequest(
                sourcePocket.Id,
                null,
                "March Enterprise Client",
                0m,
                marchDate,
                "MAR-001",
                "Distribution test revenue",
                [new FinanceEndpoints.SaleLineRequest(null, "Annual Maintenance", 1m, 1_000_000m)]));
        saleResp.StatusCode.Should().Be(HttpStatusCode.Created);

        // Configure Distribution + Rule + Owners
        var cfgResp = await _client.PutAsJsonAsync("/api/v1/finance/distribution/config",
            new ProfitDistributionEndpoints.UpdateDistributionConfigRequest(
                BaseMode: "CashBasis",
                DefaultSourcePocketId: sourcePocket.Id,
                RemainderTargetPocketId: reservePocket.Id,
                DefaultOwnerRoundingMode: "RoundDown",
                DefaultOwnerRoundingUnit: 1000m,
                IncludePendingPayroll: false,
                WarnCashExceedsAccrual: true));
        cfgResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var ruleResp = await _client.PostAsJsonAsync("/api/v1/finance/distribution/rules",
            new ProfitDistributionEndpoints.CreateDistributionRuleRequest(
                $"Reserve-{Guid.NewGuid():N}"[..16],
                null,
                "PercentageOfBase",
                "TransferToPocket",
                Percentage: 10m,
                FixedAmount: null,
                HeadcountSource: "ActiveShopUsers",
                ManualHeadcount: null,
                DefaultSourcePocketId: sourcePocket.Id,
                TargetPocketId: reservePocket.Id,
                CostCategoryId: null,
                RoundingMode: "None",
                RoundingUnit: 0m,
                SortOrder: 1,
                IsActive: true));
        ruleResp.StatusCode.Should().Be(HttpStatusCode.Created);

        var ownerResp = await _client.PostAsJsonAsync("/api/v1/finance/distribution/owners",
            new ProfitDistributionEndpoints.CreateDistributionOwnerRequest(
                "Managing Partner",
                ShopUserId: null,
                SharePercent: 100m,
                DefaultSourcePocketId: sourcePocket.Id,
                RoundingMode: "RoundDown",
                RoundingUnit: 1000m,
                SortOrder: 1,
                IsActive: true));
        ownerResp.StatusCode.Should().Be(HttpStatusCode.Created);

        // Preview CashBasis & ManualBase
        var cashPreview = await _client.GetFromJsonAsync<MonthlyDistributionDto>("/api/v1/finance/distribution/2025/3", JsonOpts);
        cashPreview.Should().NotBeNull();
        cashPreview!.Preview.DistributableBaseAmount.Should().BeGreaterThanOrEqualTo(1_000_000m);

        var draftResp = await _client.PutAsJsonAsync("/api/v1/finance/distribution/2025/3/draft",
            new SaveDistributionDraftRequest("ManualBase", 400_000m, reservePocket.Id, "Manual March target", null));
        draftResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var draftDto = await draftResp.Content.ReadFromJsonAsync<MonthlyDistributionDto>(JsonOpts);
        draftDto!.Preview.DistributableBaseAmount.Should().Be(400_000m);

        // Execute distribution run
        var execResp = await _client.PostAsJsonAsync("/api/v1/finance/distribution/2025/3/execute",
            new ExecuteDistributionRequest("ManualBase", 400_000m, reservePocket.Id, marchDate.AddDays(5), "Execute March", null));
        execResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var execDto = await execResp.Content.ReadFromJsonAsync<MonthlyDistributionDto>(JsonOpts);
        execDto!.CurrentRun.Should().NotBeNull();
        execDto.CurrentRun!.Status.Should().Be("Executed");

        // Export XLSX and CSV
        var xlsxResp = await _client.GetAsync("/api/v1/finance/reports/monthly/export?year=2025&month=3&format=xlsx&locale=en");
        xlsxResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var xlsxBytes = await xlsxResp.Content.ReadAsByteArrayAsync();
        using (var zip = new ZipArchive(new MemoryStream(xlsxBytes), ZipArchiveMode.Read))
        {
            zip.Entries.Select(e => e.FullName).Should().Contain("xl/workbook.xml");
            foreach (var entry in zip.Entries.Where(e => e.FullName.EndsWith(".xml")))
            {
                using var s = entry.Open();
                XDocument.Load(s).Root.Should().NotBeNull();
            }
        }

        var csvResp = await _client.GetAsync("/api/v1/finance/reports/monthly/export?year=2025&month=3&format=csv&locale=id");
        csvResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var csvText = Encoding.UTF8.GetString(await csvResp.Content.ReadAsByteArrayAsync());
        csvText.Should().Contain("LAPORAN KEUANGAN BULANAN");

        // Void distribution run
        var runId = execDto.CurrentRun.Id;
        var voidRunResp = await _client.PostAsJsonAsync($"/api/v1/finance/distribution/runs/{runId}/void",
            new ProfitDistributionEndpoints.VoidDistributionRunRequest("Reverting test distribution"));
        voidRunResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var voidedDto = await voidRunResp.Content.ReadFromJsonAsync<MonthlyDistributionDto>(JsonOpts);
        voidedDto!.CurrentRun.Should().BeNull();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var runEntity = await db.FinancialDistributionRuns.AsNoTracking().FirstAsync(r => r.Id == runId);
            runEntity.Status.Should().Be(DistributionRunStatus.Voided);
        }
    }

    [Fact]
    public async Task TicketPaymentSyncAndOrganizationCurrencyRollups_ShouldStayConsistent()
    {
        // Create customer & ticket
        var custResp = await _client.PostAsJsonAsync("/api/v1/customers", new CreateCustomer.Command(
            $"Finance Sync {Guid.NewGuid():N}",
            $"+628{Random.Shared.Next(100000000, 999999999)}",
            null,
            null,
            null));
        custResp.EnsureSuccessStatusCode();
        var cust = await custResp.Content.ReadFromJsonAsync<CreateCustomer.Result>();

        var ticketResp = await _client.PostAsJsonAsync("/api/v1/service-tickets", new
        {
            customerId = cust!.Id,
            deviceId = (int?)null,
            newDevice = new { deviceType = "Laptop", brand = "Asus", model = "Zenbook", serialNumber = $"SN-{Guid.NewGuid():N}" },
            complaint = "Battery replacement",
            priority = "Normal"
        });
        ticketResp.EnsureSuccessStatusCode();
        using var ticketJson = await JsonDocument.ParseAsync(await ticketResp.Content.ReadAsStreamAsync());
        var ticketId = ticketJson.RootElement.GetProperty("id").GetInt32();

        // Set billing total so payment doesn't exceed total
        var billingResp = await _client.PutAsJsonAsync($"/api/v1/service-tickets/{ticketId}/billing", new
        {
            discountAmount = 0m,
            isWaived = false,
            manualTotalAmount = 250_000m,
            clearManualOverride = false
        });
        billingResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var pockets = await _client.GetFromJsonAsync<List<FinanceEndpoints.PocketLookupDto>>("/api/v1/finance/pockets?activeOnly=true");
        var salesPocket = pockets!.First(p => p.AllowForSalesPayments);

        // Record ticket payment with pocketId -> should create TicketSale financial transaction
        var payResp = await _client.PostAsJsonAsync($"/api/v1/service-tickets/{ticketId}/payment/transactions", new
        {
            entryType = "Payment",
            amount = 250_000m,
            method = "Cash",
            referenceNumber = "TKT-SYNC-1",
            notes = "Paid at counter",
            pocketId = salesPocket.Id
        });
        payResp.StatusCode.Should().Be(HttpStatusCode.OK);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var linkedTx = await db.FinancialTransactions
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.ServiceTicketId == ticketId && t.Type == FinancialTransactionType.TicketSale && !t.IsVoided);
            linkedTx.Should().NotBeNull();
            linkedTx!.Amount.Should().Be(250_000m);
            linkedTx.PocketId.Should().Be(salesPocket.Id);
        }

        // Verify Organization Summary exposes CurrencyRollups & Finance KPIs
        var summary = await _client.GetFromJsonAsync<OrganizationWorkspaceEndpoints.OrganizationSummaryDto>("/api/v1/organizations/summary");
        summary.Should().NotBeNull();
        summary!.Workspaces.Should().NotBeEmpty();
        summary.CurrencyRollups.Should().NotBeEmpty();
        summary.CurrencyRollups!.Sum(r => r.WorkspaceCount).Should().Be(summary.TotalWorkspaces);
    }
}
