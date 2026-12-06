using Microsoft.EntityFrameworkCore;
using Servora.Api.Features.Blueprints;
using Servora.Api.Features.Settings;
using Servora.Api.Features.Shops;
using Servora.Api.Infrastructure.Data;

namespace Servora.Api.Features.Finance;

public static class FinanceProvisioningHelper
{
    public const string DefaultAssetPurchaseCode = "ASSET_PURCHASE";
    public const string DefaultBankAdminFeeCode = "BANK_ADMIN_FEE";
    public const string DefaultPostProfitAllocationCode = "POST_PROFIT_ALLOCATION";

    public static async Task EnsureWorkspaceFinanceDefaultsAsync(
        AppDbContext context,
        Shop workspace,
        CancellationToken cancellationToken = default)
    {
        var hasPockets = await context.FinancialPockets
            .AnyAsync(p => p.ShopId == workspace.Id, cancellationToken);

        if (!hasPockets)
        {
            context.FinancialPockets.AddRange(
                new FinancialPocket
                {
                    ShopId = workspace.Id,
                    Name = "Cash",
                    PocketType = PocketType.Cash,
                    AllowForSalesPayments = true,
                    OpeningBalance = 0m,
                    SortOrder = 1,
                    IsActive = true
                },
                new FinancialPocket
                {
                    ShopId = workspace.Id,
                    Name = "Bank Account",
                    PocketType = PocketType.Bank,
                    AllowForSalesPayments = true,
                    OpeningBalance = 0m,
                    SortOrder = 2,
                    IsActive = true
                },
                new FinancialPocket
                {
                    ShopId = workspace.Id,
                    Name = "Digital / E-Wallet",
                    PocketType = PocketType.DigitalWallet,
                    AllowForSalesPayments = true,
                    OpeningBalance = 0m,
                    SortOrder = 3,
                    IsActive = true
                });
            await context.SaveChangesAsync(cancellationToken);
        }

        var existingCategories = await context.CostCategories
            .Where(c => c.ShopId == workspace.Id)
            .Select(c => new { c.Name, c.Code })
            .ToListAsync(cancellationToken);

        var existingNames = existingCategories.Select(c => c.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var existingCodes = existingCategories.Where(c => !string.IsNullOrWhiteSpace(c.Code)).Select(c => c.Code!).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var defaultCategories = new (string Name, string Code, string Description, int SortOrder, bool IsPostProfitAllocation)[]
        {
            ("Operational", "OPERATIONAL", "Day-to-day supplies and operational expenses.", 1, false),
            ("Utilities", "UTILITIES", "Electricity, water, internet, and communications bills.", 2, false),
            ("Rent", "RENT", "Premises, workshop, and facility rent expenses.", 3, false),
            ("Shipping & Logistics", "SHIPPING", "Courier, delivery, and sparepart shipping charges.", 4, false),
            ("Equipment & Assets", DefaultAssetPurchaseCode, "Workshop equipment, tools, and capital asset purchases.", 5, false),
            ("Maintenance & Tools", "MAINTENANCE", "Equipment repairs, calibration, and workshop maintenance.", 6, false),
            ("Bank & Gateway Fees", DefaultBankAdminFeeCode, "Bank transfer fees, digital wallet MDR, and payment gateway fees.", 7, false),
            ("Other", "OTHER", "Miscellaneous business expenses.", 8, false)
        };

        var categoriesToAdd = defaultCategories
            .Where(d => !existingNames.Contains(d.Name) && !existingCodes.Contains(d.Code))
            .Select(d => new CostCategory
            {
                ShopId = workspace.Id,
                Name = d.Name,
                Code = d.Code,
                Description = d.Description,
                SortOrder = d.SortOrder,
                IsActive = true,
                IsPostProfitAllocation = d.IsPostProfitAllocation
            })
            .ToList();

        if (categoriesToAdd.Count > 0)
        {
            context.CostCategories.AddRange(categoriesToAdd);
            await context.SaveChangesAsync(cancellationToken);
        }

        await EnsureCountryTaxPresetsAsync(context, workspace.Id, workspace.CountryCode, replaceIfNoneOnly: true, cancellationToken);
    }

    public static async Task<IReadOnlyList<TaxRate>> EnsureCountryTaxPresetsAsync(
        AppDbContext context,
        int shopId,
        string? countryCode,
        bool replaceIfNoneOnly = true,
        CancellationToken cancellationToken = default)
    {
        var existing = await context.TaxRates
            .Where(t => t.ShopId == shopId)
            .ToListAsync(cancellationToken);

        if (replaceIfNoneOnly && existing.Count > 0)
        {
            return existing;
        }

        var country = CurrencyCountryCatalog.GetCountry(countryCode);
        var existingNames = existing.Select(t => t.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var existingCodes = existing.Where(t => !string.IsNullOrWhiteSpace(t.Code)).Select(t => t.Code!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var sortOrder = existing.Count > 0 ? existing.Max(t => t.SortOrder) + 10 : 10;
        var hasDefault = existing.Any(t => t.IsDefault);

        var added = new List<TaxRate>();
        foreach (var preset in country.TaxPresets)
        {
            if (existingNames.Contains(preset.Name) || (!string.IsNullOrWhiteSpace(preset.Code) && existingCodes.Contains(preset.Code)))
            {
                continue;
            }

            var isDefault = !hasDefault && preset.IsDefault;
            if (isDefault) hasDefault = true;

            var entity = new TaxRate
            {
                ShopId = shopId,
                Name = preset.Name,
                Code = preset.Code,
                RatePercent = preset.RatePercent,
                TaxType = preset.TaxType,
                IsDefault = isDefault,
                IsActive = true,
                SortOrder = sortOrder
            };
            sortOrder += 10;
            added.Add(entity);
        }

        if (added.Count > 0)
        {
            context.TaxRates.AddRange(added);
            await context.SaveChangesAsync(cancellationToken);
        }

        return existing.Concat(added).OrderBy(t => t.SortOrder).ThenBy(t => t.Id).ToList();
    }

    public static async Task<WorkspaceFeatureConfig> ApplySetupTemplateAsync(
        AppDbContext context,
        Shop workspace,
        string templateKey,
        CancellationToken cancellationToken = default)
    {
        await EnsureWorkspaceFinanceDefaultsAsync(context, workspace, cancellationToken);

        var currentConfig = IndustryBlueprintCatalog.DeserializeFeatureConfig(
            workspace.FeatureConfig,
            workspace.IndustryBlueprintKey,
            workspace.OperatingMode);

        var normalizedKey = templateKey.Trim().ToLowerInvariant();
        var existingPockets = await context.FinancialPockets
            .Where(p => p.ShopId == workspace.Id)
            .ToListAsync(cancellationToken);
        var existingPocketNames = existingPockets.Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var existingCategories = await context.CostCategories
            .Where(c => c.ShopId == workspace.Id)
            .ToListAsync(cancellationToken);
        var existingCategoryCodes = existingCategories
            .Where(c => !string.IsNullOrWhiteSpace(c.Code))
            .Select(c => c.Code!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var nextSort = existingPockets.Count > 0 ? existingPockets.Max(p => p.SortOrder) + 1 : 1;
        var roundingDefault = CurrencyCountryCatalog.GetDefaultRoundingIncrement(workspace.CurrencyCode);

        WorkspaceFeatureConfig updatedConfig;
        switch (normalizedKey)
        {
            case "retail_repair_sme":
                if (!existingPocketNames.Contains("General Reserves / Savings"))
                {
                    context.FinancialPockets.Add(new FinancialPocket
                    {
                        ShopId = workspace.Id,
                        Name = "General Reserves / Savings",
                        PocketType = PocketType.Savings,
                        AllowForSalesPayments = false,
                        OpeningBalance = 0m,
                        SortOrder = nextSort++,
                        IsActive = true
                    });
                }
                updatedConfig = currentConfig with
                {
                    EnableFinance = true,
                    EnableStandaloneSales = true,
                    EnableOperationalFloats = false,
                    EnableExternalReconciliation = true,
                    EnableMonthEndClose = true,
                    EnableProfitDistribution = false
                };
                break;

            case "partnership_profit_split":
                if (!existingPocketNames.Contains("Operational Cash Float"))
                {
                    context.FinancialPockets.Add(new FinancialPocket
                    {
                        ShopId = workspace.Id,
                        Name = "Operational Cash Float",
                        PocketType = PocketType.Cash,
                        AllowForSalesPayments = false,
                        AccountGroup = "Cash Drawer",
                        IsOperationalFloat = true,
                        TargetFloatBalance = 0m,
                        OpeningBalance = 0m,
                        SortOrder = nextSort++,
                        IsActive = true
                    });
                }
                if (!existingPocketNames.Contains("Business Reserves"))
                {
                    context.FinancialPockets.Add(new FinancialPocket
                    {
                        ShopId = workspace.Id,
                        Name = "Business Reserves",
                        PocketType = PocketType.Savings,
                        AllowForSalesPayments = false,
                        OpeningBalance = 0m,
                        SortOrder = nextSort++,
                        IsActive = true
                    });
                }
                if (!existingCategoryCodes.Contains(DefaultPostProfitAllocationCode))
                {
                    context.CostCategories.Add(new CostCategory
                    {
                        ShopId = workspace.Id,
                        Name = "Post-Profit Allocation",
                        Code = DefaultPostProfitAllocationCode,
                        Description = "Charitable, tithe, or post-profit allocation expenses.",
                        SortOrder = existingCategories.Count > 0 ? existingCategories.Max(c => c.SortOrder) + 1 : 9,
                        IsActive = true,
                        IsPostProfitAllocation = true
                    });
                }

                var hasDistConfig = await context.ProfitDistributionConfigs
                    .AnyAsync(c => c.ShopId == workspace.Id, cancellationToken);
                if (!hasDistConfig)
                {
                    context.ProfitDistributionConfigs.Add(new ProfitDistributionConfig
                    {
                        ShopId = workspace.Id,
                        BaseMode = DistributionBaseMode.CashBasis,
                        DefaultOwnerRoundingMode = roundingDefault >= 10m ? DistributionRoundingMode.RoundDown : DistributionRoundingMode.None,
                        DefaultOwnerRoundingUnit = roundingDefault,
                        IncludePendingPayroll = true,
                        WarnCashExceedsAccrual = true
                    });
                }

                updatedConfig = currentConfig with
                {
                    EnableFinance = true,
                    EnableStandaloneSales = true,
                    EnableOperationalFloats = true,
                    EnableExternalReconciliation = true,
                    EnableMonthEndClose = true,
                    EnableProfitDistribution = true
                };
                break;

            case "internal_cost_center":
                updatedConfig = currentConfig with
                {
                    EnableFinance = true,
                    EnableStandaloneSales = false,
                    EnableOperationalFloats = false,
                    EnableExternalReconciliation = false,
                    EnableMonthEndClose = true,
                    EnableProfitDistribution = false
                };
                break;

            default:
                throw new ArgumentException($"Unknown finance setup template '{templateKey}'.", nameof(templateKey));
        }

        workspace.FeatureConfig = IndustryBlueprintCatalog.SerializeFeatureConfig(updatedConfig);
        await context.SaveChangesAsync(cancellationToken);
        return updatedConfig;
    }
}
