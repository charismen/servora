using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Servora.Api.Features.Identity.Permissions;
using Servora.Api.Features.Settings;
using Servora.Api.Infrastructure.Activity;
using Servora.Api.Infrastructure.Data;
using Servora.Api.Infrastructure.ShopContext;

namespace Servora.Api.Features.Finance;

public static class TaxRateEndpoints
{
    public sealed record TaxRateDto(
        int Id,
        string Name,
        string? Code,
        decimal RatePercent,
        string TaxType,
        bool IsDefault,
        bool IsActive,
        int SortOrder);

    public sealed record UpsertTaxRateRequest(
        string Name,
        string? Code,
        decimal RatePercent,
        TaxRateScope TaxType = TaxRateScope.Both,
        bool IsDefault = false,
        bool IsActive = true,
        int SortOrder = 0);

    public sealed record ApplyCountryPresetsRequest(
        string? CountryCode = null,
        bool ReplaceExisting = false);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/settings/currencies-countries", () =>
        {
            return Results.Ok(new
            {
                DefaultCountryCode = CurrencyCountryCatalog.DefaultCountryCode,
                DefaultCurrencyCode = CurrencyCountryCatalog.DefaultCurrencyCode,
                Currencies = CurrencyCountryCatalog.Currencies,
                Countries = CurrencyCountryCatalog.Countries
            });
        })
        .WithName("GetCurrenciesAndCountries")
        .WithOpenApi()
        .RequireAuthorization();

        app.MapGet("/tax-rates", async (
            [FromQuery] bool? activeOnly,
            [FromQuery] TaxRateScope? scope,
            AppDbContext context,
            IShopContext shopContext,
            CancellationToken cancellationToken) =>
        {
            var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
            var query = context.TaxRates
                .AsNoTracking()
                .Where(t => t.ShopId == shopId);

            if (activeOnly == true)
            {
                query = query.Where(t => t.IsActive);
            }

            if (scope.HasValue && scope.Value != TaxRateScope.Both)
            {
                query = query.Where(t => t.TaxType == TaxRateScope.Both || t.TaxType == scope.Value);
            }

            var items = await query
                .OrderBy(t => t.SortOrder)
                .ThenBy(t => t.Name)
                .Select(t => new TaxRateDto(
                    t.Id,
                    t.Name,
                    t.Code,
                    t.RatePercent,
                    t.TaxType.ToString(),
                    t.IsDefault,
                    t.IsActive,
                    t.SortOrder))
                .ToListAsync(cancellationToken);

            return Results.Ok(items);
        })
        .WithName("GetTaxRates")
        .WithOpenApi()
        .RequireAuthorization();

        app.MapPost("/tax-rates", async (
            [FromBody] UpsertTaxRateRequest request,
            AppDbContext context,
            IShopContext shopContext,
            IActivityLogger activityLogger,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return Results.BadRequest(new { message = "Tax rate name is required." });
            }
            if (request.RatePercent < 0m || request.RatePercent > 100m)
            {
                return Results.BadRequest(new { message = "Tax rate percentage must be between 0 and 100." });
            }

            var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
            var trimmedName = request.Name.Trim();
            var exists = await context.TaxRates
                .AnyAsync(t => t.ShopId == shopId && t.Name == trimmedName, cancellationToken);
            if (exists)
            {
                return Results.Conflict(new { message = $"A tax rate named '{trimmedName}' already exists." });
            }

            if (request.IsDefault)
            {
                var existingDefaults = await context.TaxRates
                    .Where(t => t.ShopId == shopId && t.IsDefault)
                    .ToListAsync(cancellationToken);
                foreach (var d in existingDefaults)
                {
                    d.IsDefault = false;
                }
            }

            var taxRate = new TaxRate
            {
                ShopId = shopId,
                Name = trimmedName,
                Code = string.IsNullOrWhiteSpace(request.Code) ? null : request.Code.Trim().ToUpperInvariant(),
                RatePercent = Math.Round(request.RatePercent, 4, MidpointRounding.AwayFromZero),
                TaxType = request.TaxType,
                IsDefault = request.IsDefault,
                IsActive = request.IsActive,
                SortOrder = request.SortOrder
            };

            context.TaxRates.Add(taxRate);
            await context.SaveChangesAsync(cancellationToken);

            await activityLogger.LogAsync(
                "TaxRate",
                taxRate.Id,
                "TaxRateCreated",
                $"Created tax rate '{taxRate.Name}' ({taxRate.RatePercent:0.##}%)",
                cancellationToken: cancellationToken);

            return Results.Created($"/api/v1/tax-rates/{taxRate.Id}", new TaxRateDto(
                taxRate.Id,
                taxRate.Name,
                taxRate.Code,
                taxRate.RatePercent,
                taxRate.TaxType.ToString(),
                taxRate.IsDefault,
                taxRate.IsActive,
                taxRate.SortOrder));
        })
        .WithName("CreateTaxRate")
        .WithOpenApi()
        .RequireAuthorization(ApplicationPermissions.SettingsWrite);

        app.MapPut("/tax-rates/{id:int}", async (
            int id,
            [FromBody] UpsertTaxRateRequest request,
            AppDbContext context,
            IShopContext shopContext,
            IActivityLogger activityLogger,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return Results.BadRequest(new { message = "Tax rate name is required." });
            }
            if (request.RatePercent < 0m || request.RatePercent > 100m)
            {
                return Results.BadRequest(new { message = "Tax rate percentage must be between 0 and 100." });
            }

            var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
            var taxRate = await context.TaxRates
                .FirstOrDefaultAsync(t => t.Id == id && t.ShopId == shopId, cancellationToken);
            if (taxRate is null) return Results.NotFound();

            var trimmedName = request.Name.Trim();
            var duplicate = await context.TaxRates
                .AnyAsync(t => t.ShopId == shopId && t.Id != id && t.Name == trimmedName, cancellationToken);
            if (duplicate)
            {
                return Results.Conflict(new { message = $"A tax rate named '{trimmedName}' already exists." });
            }

            if (request.IsDefault)
            {
                var otherDefaults = await context.TaxRates
                    .Where(t => t.ShopId == shopId && t.Id != id && t.IsDefault)
                    .ToListAsync(cancellationToken);
                foreach (var d in otherDefaults)
                {
                    d.IsDefault = false;
                }
            }

            taxRate.Name = trimmedName;
            taxRate.Code = string.IsNullOrWhiteSpace(request.Code) ? null : request.Code.Trim().ToUpperInvariant();
            taxRate.RatePercent = Math.Round(request.RatePercent, 4, MidpointRounding.AwayFromZero);
            taxRate.TaxType = request.TaxType;
            taxRate.IsDefault = request.IsDefault;
            taxRate.IsActive = request.IsActive;
            taxRate.SortOrder = request.SortOrder;

            await context.SaveChangesAsync(cancellationToken);

            await activityLogger.LogAsync(
                "TaxRate",
                taxRate.Id,
                "TaxRateUpdated",
                $"Updated tax rate '{taxRate.Name}' ({taxRate.RatePercent:0.##}%)",
                cancellationToken: cancellationToken);

            return Results.Ok(new TaxRateDto(
                taxRate.Id,
                taxRate.Name,
                taxRate.Code,
                taxRate.RatePercent,
                taxRate.TaxType.ToString(),
                taxRate.IsDefault,
                taxRate.IsActive,
                taxRate.SortOrder));
        })
        .WithName("UpdateTaxRate")
        .WithOpenApi()
        .RequireAuthorization(ApplicationPermissions.SettingsWrite);

        app.MapDelete("/tax-rates/{id:int}", async (
            int id,
            AppDbContext context,
            IShopContext shopContext,
            IActivityLogger activityLogger,
            CancellationToken cancellationToken) =>
        {
            var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
            var taxRate = await context.TaxRates
                .FirstOrDefaultAsync(t => t.Id == id && t.ShopId == shopId, cancellationToken);
            if (taxRate is null) return Results.NotFound();

            var usedInTx = await context.FinancialTransactions
                .AnyAsync(t => t.ShopId == shopId && t.TaxRateId == id, cancellationToken);
            var usedInTickets = await context.ServiceTickets
                .AnyAsync(t => t.ShopId == shopId && t.TaxRateId == id, cancellationToken);

            if (usedInTx || usedInTickets)
            {
                taxRate.IsActive = false;
                taxRate.IsDefault = false;
                await context.SaveChangesAsync(cancellationToken);
                return Results.Ok(new { deactivated = true, deleted = false });
            }

            context.TaxRates.Remove(taxRate);
            await context.SaveChangesAsync(cancellationToken);

            await activityLogger.LogAsync(
                "TaxRate",
                id,
                "TaxRateDeleted",
                $"Deleted tax rate '{taxRate.Name}'",
                cancellationToken: cancellationToken);

            return Results.Ok(new { deactivated = false, deleted = true });
        })
        .WithName("DeleteTaxRate")
        .WithOpenApi()
        .RequireAuthorization(ApplicationPermissions.SettingsWrite);

        app.MapPost("/tax-rates/apply-country-presets", async (
            [FromBody] ApplyCountryPresetsRequest request,
            AppDbContext context,
            IShopContext shopContext,
            IActivityLogger activityLogger,
            CancellationToken cancellationToken) =>
        {
            var workspace = await shopContext.GetCurrentWorkspaceAsync(cancellationToken);
            var country = CurrencyCountryCatalog.GetCountry(request.CountryCode ?? workspace.CountryCode);

            if (request.ReplaceExisting)
            {
                var existing = await context.TaxRates
                    .Where(t => t.ShopId == workspace.Id)
                    .ToListAsync(cancellationToken);

                foreach (var item in existing)
                {
                    var isReferenced = await context.FinancialTransactions.AnyAsync(t => t.TaxRateId == item.Id, cancellationToken)
                        || await context.ServiceTickets.AnyAsync(t => t.TaxRateId == item.Id, cancellationToken);
                    if (isReferenced)
                    {
                        item.IsActive = false;
                        item.IsDefault = false;
                    }
                    else
                    {
                        context.TaxRates.Remove(item);
                    }
                }
                await context.SaveChangesAsync(cancellationToken);
            }

            var rates = await FinanceProvisioningHelper.EnsureCountryTaxPresetsAsync(
                context,
                workspace.Id,
                country.Code,
                replaceIfNoneOnly: false,
                cancellationToken);

            await activityLogger.LogAsync(
                "TaxRate",
                workspace.Id,
                "CountryTaxPresetsApplied",
                $"Applied tax presets for {country.Name} ({country.Code})",
                cancellationToken: cancellationToken);

            return Results.Ok(rates.Select(t => new TaxRateDto(
                t.Id,
                t.Name,
                t.Code,
                t.RatePercent,
                t.TaxType.ToString(),
                t.IsDefault,
                t.IsActive,
                t.SortOrder)));
        })
        .WithName("ApplyCountryTaxPresets")
        .WithOpenApi()
        .RequireAuthorization(ApplicationPermissions.SettingsWrite);
    }
}
