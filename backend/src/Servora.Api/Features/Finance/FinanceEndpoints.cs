using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Servora.Api.Features.Blueprints;
using Servora.Api.Features.Identity.Permissions;
using Servora.Api.Features.Inventory;
using Servora.Api.Features.Payroll;
using Servora.Api.Features.ServiceTickets;
using Servora.Api.Features.Settings;
using Servora.Api.Features.Shops;
using Servora.Api.Infrastructure.Activity;
using Servora.Api.Infrastructure.Data;
using Servora.Api.Infrastructure.ShopContext;

namespace Servora.Api.Features.Finance;

public static class FinanceEndpoints
{
    public sealed record PocketLookupDto(
        int Id,
        string Name,
        string PocketType,
        bool AllowForSalesPayments,
        decimal OpeningBalance,
        decimal? CurrentBalance,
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

    public sealed record CreatePocketRequest(
        string Name,
        string PocketType,
        bool AllowForSalesPayments,
        decimal OpeningBalance,
        string? Notes,
        int? SortOrder,
        string? AccountGroup = null,
        bool IsOperationalFloat = false,
        decimal? TargetFloatBalance = null,
        int? DefaultSettlementPocketId = null,
        decimal? DefaultFeePercent = null,
        decimal? DefaultFixedFee = null);

    public sealed record UpdatePocketRequest(
        string Name,
        string PocketType,
        bool AllowForSalesPayments,
        decimal OpeningBalance,
        string? Notes,
        int? SortOrder,
        bool? IsActive,
        string? AccountGroup = null,
        bool? IsOperationalFloat = null,
        decimal? TargetFloatBalance = null,
        int? DefaultSettlementPocketId = null,
        decimal? DefaultFeePercent = null,
        decimal? DefaultFixedFee = null);

    public sealed record CostCategoryDto(
        int Id,
        string Name,
        string? Code,
        string? Description,
        int SortOrder,
        bool IsActive,
        int TransactionCount,
        bool IsPostProfitAllocation = false);

    public sealed record CreateCostCategoryRequest(
        string Name,
        string? Code,
        string? Description,
        int? SortOrder,
        bool IsPostProfitAllocation = false);

    public sealed record UpdateCostCategoryRequest(
        string Name,
        string? Code,
        string? Description,
        int? SortOrder,
        bool? IsActive,
        bool? IsPostProfitAllocation = null);

    public sealed record TransactionItemDto(
        int Id,
        int? InventoryItemId,
        string? InventorySku,
        string Description,
        decimal Quantity,
        decimal UnitPrice,
        decimal LineTotal,
        decimal? CostPriceSnapshot,
        bool IsTaxExempt = false,
        decimal TaxAmount = 0m);

    public sealed record TransactionListItemDto(
        int Id,
        string TransactionNumber,
        string Type,
        string Direction,
        int PocketId,
        string PocketName,
        string PocketType,
        decimal SubtotalAmount,
        decimal DiscountAmount,
        decimal ShippingAmount,
        decimal Amount,
        DateTimeOffset TransactionDate,
        string? ReferenceNumber,
        string? CounterpartyName,
        string? Notes,
        int? ServiceTicketId,
        string? ServiceTicketNumber,
        int? CustomerId,
        string? CustomerName,
        int? CostCategoryId,
        string? CostCategoryName,
        int? AssetId,
        string? AssetTag,
        int? PayrollPayoutId,
        string? TransferGroupKey,
        int ItemCount,
        string CreatedByName,
        DateTimeOffset CreatedAt,
        bool IsVoided,
        DateTimeOffset? VoidedAt,
        string? VoidedByName,
        string? VoidReason,
        bool IsReconciled = false,
        DateTimeOffset? ReconciledAt = null,
        string? ReconciledByName = null,
        string? ExternalReference = null,
        decimal? RunningBalance = null,
        int? DistributionRunId = null,
        int? DistributionOwnerId = null,
        int? TaxRateId = null,
        string? TaxRateNameSnapshot = null,
        decimal TaxRatePercent = 0m,
        string TaxCalculationMode = "Exclusive",
        decimal TaxAmount = 0m,
        decimal NetAmount = 0m,
        bool ServiceTicketIsDeleted = false);

    public sealed record TransactionDetailDto(
        int Id,
        string TransactionNumber,
        string Type,
        string Direction,
        int PocketId,
        string PocketName,
        string PocketType,
        decimal SubtotalAmount,
        decimal DiscountAmount,
        decimal ShippingAmount,
        decimal Amount,
        DateTimeOffset TransactionDate,
        string? ReferenceNumber,
        string? CounterpartyName,
        string? Notes,
        int? ServiceTicketId,
        string? ServiceTicketNumber,
        int? PaymentRecordId,
        int? CustomerId,
        string? CustomerName,
        int? CostCategoryId,
        string? CostCategoryName,
        int? AssetId,
        string? AssetTag,
        string? AssetName,
        int? PayrollPayoutId,
        string? TransferGroupKey,
        string CreatedByName,
        DateTimeOffset CreatedAt,
        bool IsVoided,
        DateTimeOffset? VoidedAt,
        string? VoidedByName,
        string? VoidReason,
        IReadOnlyList<TransactionItemDto> Items,
        bool OverdraftWarning = false,
        decimal? ResultingPocketBalance = null,
        bool IsReconciled = false,
        DateTimeOffset? ReconciledAt = null,
        string? ReconciledByName = null,
        string? ExternalReference = null,
        int? DistributionRunId = null,
        int? DistributionOwnerId = null,
        string? CustomerPhone = null,
        int? TaxRateId = null,
        string? TaxRateNameSnapshot = null,
        decimal TaxRatePercent = 0m,
        string TaxCalculationMode = "Exclusive",
        decimal TaxAmount = 0m,
        decimal NetAmount = 0m,
        bool ServiceTicketIsDeleted = false);

    public sealed record SaleReceiptItemDto(
        int Id,
        string? InventorySku,
        string Description,
        decimal Quantity,
        decimal UnitPrice,
        decimal LineTotal,
        bool IsTaxExempt = false);

    public sealed record SaleReceiptDto(
        int Id,
        string TransactionNumber,
        string Type,
        DateTimeOffset TransactionDate,
        string? CustomerName,
        string? CustomerPhone,
        string PocketName,
        string PocketType,
        string? ReferenceNumber,
        string? Notes,
        string CashierName,
        decimal SubtotalAmount,
        decimal DiscountAmount,
        decimal ShippingAmount,
        decimal TotalAmount,
        bool IsVoided,
        string? VoidReason,
        DateTimeOffset? VoidedAt,
        IReadOnlyList<SaleReceiptItemDto> Items,
        string ShopName,
        string? LogoUrl,
        string PhoneNumber,
        string WhatsAppNumber,
        string Address,
        string ReceiptFooter,
        string CurrencyCode,
        bool ShowPhoneNumber,
        string DefaultPaperFormat,
        string? TaxRateName = null,
        decimal TaxRatePercent = 0m,
        string TaxCalculationMode = "Exclusive",
        decimal TaxAmount = 0m,
        decimal NetAmount = 0m,
        string TaxRegistrationNumber = "",
        string CountryCode = "ID",
        bool ShowTaxBreakdown = true,
        bool ShowTaxRegistrationNumber = true,
        bool MaskPhoneCountryCode = false,
        bool MaskWhatsAppCountryCode = false);

    public sealed record TransactionPrintDefaultsDto(
        string DefaultPaperFormat,
        bool ShowPhoneNumber,
        bool ShowTaxBreakdown = true,
        bool ShowTaxRegistrationNumber = true);

    public sealed record TransactionPageDto(
        IReadOnlyList<TransactionListItemDto> Items,
        int TotalCount,
        int Page,
        int PageSize,
        decimal TotalIn,
        decimal TotalOut,
        bool RunningBalanceAvailable = false);

    public sealed record SaleLineRequest(
        int? InventoryItemId,
        string? Description,
        decimal Quantity,
        decimal UnitPrice,
        bool IsTaxExempt = false);

    public sealed record CreateStandaloneSaleRequest(
        int PocketId,
        int? CustomerId,
        string? CustomerName,
        decimal DiscountAmount,
        DateTimeOffset? TransactionDate,
        string? ReferenceNumber,
        string? Notes,
        IReadOnlyList<SaleLineRequest> Items,
        int? TaxRateId = null,
        string? TaxCalculationMode = null,
        int? ServiceTicketId = null);

    public sealed record CreateSaleRefundRequest(
        int PocketId,
        int? OriginalSaleTransactionId,
        int? CustomerId,
        string? CustomerName,
        decimal Amount,
        DateTimeOffset? TransactionDate,
        string? ReferenceNumber,
        string? Notes,
        bool ReturnInventoryItems = false);

    public sealed record PurchaseLineRequest(
        int? InventoryItemId,
        string? Description,
        decimal Quantity,
        decimal UnitCost,
        bool UpdateCostPrice = true,
        bool IsTaxExempt = false);

    public sealed record CreatePurchaseRequest(
        int PocketId,
        string? SupplierName,
        string? InvoiceNumber,
        decimal DiscountAmount,
        decimal ShippingAmount,
        DateTimeOffset? TransactionDate,
        string? Notes,
        IReadOnlyList<PurchaseLineRequest> Items,
        int? TaxRateId = null,
        string? TaxCalculationMode = null,
        int? ServiceTicketId = null);

    public sealed record CreateCostRequest(
        int PocketId,
        int CostCategoryId,
        decimal Amount,
        DateTimeOffset? TransactionDate,
        string? CounterpartyName,
        string? ReferenceNumber,
        string? Notes,
        int? AssetId,
        int? TaxRateId = null,
        string? TaxCalculationMode = null,
        int? ServiceTicketId = null);

    public sealed record UpdateCostMetadataRequest(
        int CostCategoryId,
        string? CounterpartyName,
        string? ReferenceNumber,
        string? Notes,
        int? AssetId,
        int? ServiceTicketId = null);

    public sealed record CreateTransferRequest(
        int FromPocketId,
        int ToPocketId,
        decimal Amount,
        decimal TransferFee,
        DateTimeOffset? TransactionDate,
        string? ReferenceNumber,
        string? Notes);

    public sealed record TransferResultDto(
        string TransferGroupKey,
        TransactionDetailDto OutTransaction,
        TransactionDetailDto InTransaction,
        TransactionDetailDto? FeeTransaction,
        bool OverdraftWarning,
        decimal ResultingFromPocketBalance);

    public sealed record VoidTransactionRequest(string Reason, bool ConfirmTicketSync = false);
    public sealed record CloseMonthRequest(string? Notes);
    public sealed record ReopenMonthRequest(string Reason);

    public sealed record CreateOwnerDrawRequest(
        int PocketId,
        decimal Amount,
        int? DistributionOwnerId,
        string? OwnerName,
        DateTimeOffset? TransactionDate,
        string? ReferenceNumber,
        string? Notes);

    public sealed record CreateCapitalInjectionRequest(
        int PocketId,
        decimal Amount,
        int? DistributionOwnerId,
        string? OwnerName,
        DateTimeOffset? TransactionDate,
        string? ReferenceNumber,
        string? Notes);

    public sealed record ReconcileTransactionRequest(
        bool IsReconciled,
        string? ExternalReference = null);

    public sealed record BatchReconcileRequest(
        IReadOnlyList<int> TransactionIds,
        bool IsReconciled,
        string? ExternalReference = null);

    public sealed record QuickInventoryRequest(
        string Name,
        string Sku,
        int? CategoryId = null,
        string? Unit = null,
        decimal CostPrice = 0m,
        decimal? SalePrice = null,
        string? SupplierName = null);

    public sealed record ApplySetupTemplateRequest(string TemplateKey);

    public sealed record UpdateFinanceFeatureConfigRequest(
        bool EnableFinance,
        bool EnableStandaloneSales,
        bool EnableOperationalFloats,
        bool EnableExternalReconciliation,
        bool EnableMonthEndClose,
        bool EnableProfitDistribution);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/finance/pockets", GetPocketsAsync)
            .WithName("GetFinancialPockets")
            .WithOpenApi()
            .RequireAuthorization();

        app.MapPost("/finance/pockets", CreatePocketAsync)
            .WithName("CreateFinancialPocket")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsManage);

        app.MapPut("/finance/pockets/{id:int}", UpdatePocketAsync)
            .WithName("UpdateFinancialPocket")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsManage);

        app.MapDelete("/finance/pockets/{id:int}", DeletePocketAsync)
            .WithName("DeleteFinancialPocket")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsManage);

        app.MapPost("/finance/pockets/{id:int}/restore", RestorePocketAsync)
            .WithName("RestoreFinancialPocket")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsManage);

        app.MapGet("/finance/cost-categories", GetCostCategoriesAsync)
            .WithName("GetCostCategories")
            .WithOpenApi()
            .RequireAuthorization();

        app.MapPost("/finance/cost-categories", CreateCostCategoryAsync)
            .WithName("CreateCostCategory")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsManage);

        app.MapPut("/finance/cost-categories/{id:int}", UpdateCostCategoryAsync)
            .WithName("UpdateCostCategory")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsManage);

        app.MapDelete("/finance/cost-categories/{id:int}", DeleteCostCategoryAsync)
            .WithName("DeleteCostCategory")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsManage);

        app.MapGet("/finance/balances", GetBalancesAsync)
            .WithName("GetFinancialBalances")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsRead);

        app.MapGet("/finance", GetTransactionsAsync)
            .WithName("GetFinancialTransactions")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsRead);

        app.MapGet("/finance/{id:int}", GetTransactionByIdAsync)
            .WithName("GetFinancialTransactionById")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsRead);

        app.MapGet("/finance/print-defaults", GetTransactionPrintDefaultsAsync)
            .WithName("GetTransactionPrintDefaults")
            .WithOpenApi()
            .RequireAuthorization();

        app.MapGet("/finance/{id:int}/receipt", GetTransactionReceiptAsync)
            .WithName("GetTransactionReceipt")
            .WithOpenApi()
            .RequireAuthorization();

        app.MapPost("/finance/sales", CreateStandaloneSaleAsync)
            .WithName("CreateStandaloneSale")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsWrite);

        app.MapPost("/finance/sale-refunds", CreateSaleRefundAsync)
            .WithName("CreateSaleRefund")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsWrite);

        app.MapPost("/finance/purchases", CreatePurchaseAsync)
            .WithName("CreatePurchaseTransaction")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsWrite);

        app.MapPost("/finance/costs", CreateCostAsync)
            .WithName("CreateCostTransaction")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsWrite);

        app.MapPut("/finance/costs/{id:int}", UpdateCostMetadataAsync)
            .WithName("UpdateCostTransactionMetadata")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsWrite);

        app.MapPost("/finance/transfers", CreateTransferAsync)
            .WithName("CreatePocketTransfer")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsWrite);

        app.MapPost("/finance/owner-draws", CreateOwnerDrawAsync)
            .WithName("CreateOwnerDraw")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsManage);

        app.MapPost("/finance/capital-injections", CreateCapitalInjectionAsync)
            .WithName("CreateCapitalInjection")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsManage);

        app.MapPatch("/finance/{id:int}/reconcile", ReconcileTransactionAsync)
            .WithName("ReconcileFinancialTransaction")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsWrite);

        app.MapPost("/finance/reconcile-batch", BatchReconcileTransactionsAsync)
            .WithName("BatchReconcileFinancialTransactions")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsWrite);

        app.MapPost("/finance/{id:int}/void", VoidTransactionAsync)
            .WithName("VoidFinancialTransaction")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsManage);

        app.MapPost("/finance/quick-inventory", QuickCreateInventoryItemAsync)
            .WithName("QuickCreateFinanceInventoryItem")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.InventoryWrite);

        app.MapGet("/finance/reports/monthly", GetMonthlyReportAsync)
            .WithName("GetMonthlyFinancialReport")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsRead);

        app.MapGet("/finance/reports/monthly/export", ExportMonthlyReportAsync)
            .WithName("ExportMonthlyFinancialReport")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsRead);

        app.MapPost("/finance/months/{year:int}/{month:int}/close", CloseMonthAsync)
            .WithName("CloseFinancialMonth")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsManage);

        app.MapPost("/finance/months/{year:int}/{month:int}/reopen", ReopenMonthAsync)
            .WithName("ReopenFinancialMonth")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsManage);

        app.MapPost("/finance/setup-templates/apply", ApplySetupTemplateEndpointAsync)
            .WithName("ApplyFinanceSetupTemplate")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.SettingsWrite);

        app.MapPut("/finance/feature-config", UpdateFinanceFeatureConfigAsync)
            .WithName("UpdateFinanceFeatureConfig")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.SettingsWrite);
    }

    // ─── Pockets ───────────────────────────────────────────────────────────────

    private static async Task<IResult> GetPocketsAsync(
        bool? includeArchived,
        bool? forSales,
        AppDbContext context,
        IShopContext shopContext,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var canReadBalances = await HasAnyPermissionAsync(context, principal, shopId, [ApplicationPermissions.TransactionsRead], cancellationToken);
        var canLookup = canReadBalances || await HasAnyPermissionAsync(
            context,
            principal,
            shopId,
            [
                ApplicationPermissions.TransactionsWrite,
                ApplicationPermissions.TransactionsManage,
                ApplicationPermissions.ServiceTicketsRead,
                ApplicationPermissions.ServiceTicketsWrite,
                ApplicationPermissions.InventoryWrite,
                ApplicationPermissions.AssetsWrite,
                ApplicationPermissions.PayrollManage,
                ApplicationPermissions.SettingsWrite
            ],
            cancellationToken);

        if (!canLookup) return Results.Forbid();

        var summary = await TransactionLedgerService.GetPocketBalancesAsync(
            context,
            shopId,
            includeArchived: (includeArchived ?? false) && canReadBalances,
            cancellationToken: cancellationToken);

        var list = summary.Pockets
            .Where(p => !(forSales ?? false) || (p.IsActive && p.AllowForSalesPayments))
            .Select(p => new PocketLookupDto(
                p.Id,
                p.Name,
                p.PocketType,
                p.AllowForSalesPayments,
                canReadBalances ? p.OpeningBalance : 0m,
                canReadBalances ? p.CurrentBalance : null,
                canReadBalances && p.IsNegative,
                p.Notes,
                p.SortOrder,
                p.IsActive,
                p.ArchivedAt,
                p.TransactionCount,
                p.AccountGroup,
                p.IsOperationalFloat,
                p.TargetFloatBalance,
                canReadBalances ? p.FloatDeficit : null,
                canReadBalances ? p.FloatSurplus : null,
                p.DefaultSettlementPocketId,
                p.DefaultSettlementPocketName,
                p.DefaultFeePercent,
                p.DefaultFixedFee))
            .ToList();

        return Results.Ok(list);
    }

    private static async Task<IResult> CreatePocketAsync(
        [FromBody] CreatePocketRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        CancellationToken cancellationToken)
    {
        var name = TrimOrNull(request.Name);
        if (name is null || name.Length > 120)
            return Validation(("name", "Account name is required and must be 120 characters or fewer."));

        if (!TryParseDefined(request.PocketType, out PocketType pocketType))
            return Validation(("pocketType", "Invalid account type."));

        var accountGroup = TrimOrNull(request.AccountGroup);
        var pocketErrors = ValidatePocketOptions(
            accountGroup,
            request.TargetFloatBalance,
            request.DefaultFeePercent,
            request.DefaultFixedFee,
            request.DefaultSettlementPocketId,
            selfPocketId: null);
        if (pocketErrors.Count > 0) return Validation(pocketErrors);

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var (_, decimalPlaces) = await TransactionLedgerService.GetShopCurrencyAsync(context, shopId, cancellationToken);
        var exists = await context.FinancialPockets
            .AnyAsync(p => p.ShopId == shopId && p.Name == name, cancellationToken);
        if (exists)
            return Validation(("name", "An account with this name already exists."));

        if (request.DefaultSettlementPocketId.HasValue)
        {
            var settlementExists = await context.FinancialPockets
                .AnyAsync(p => p.Id == request.DefaultSettlementPocketId.Value && p.ShopId == shopId, cancellationToken);
            if (!settlementExists)
                return Validation(("defaultSettlementPocketId", "Default settlement account was not found."));
        }

        var nextOrder = request.SortOrder ?? ((await context.FinancialPockets
            .Where(p => p.ShopId == shopId)
            .MaxAsync(p => (int?)p.SortOrder, cancellationToken)) ?? 0) + 1;

        var pocket = new FinancialPocket
        {
            ShopId = shopId,
            Name = name,
            PocketType = pocketType,
            AllowForSalesPayments = request.AllowForSalesPayments,
            OpeningBalance = FinancialLedgerCalculator.RoundMoney(request.OpeningBalance, decimalPlaces),
            AccountGroup = accountGroup,
            IsOperationalFloat = request.IsOperationalFloat,
            TargetFloatBalance = request.TargetFloatBalance.HasValue
                ? FinancialLedgerCalculator.RoundMoney(request.TargetFloatBalance.Value, decimalPlaces)
                : null,
            DefaultSettlementPocketId = request.DefaultSettlementPocketId,
            DefaultFeePercent = request.DefaultFeePercent.HasValue ? Math.Round(request.DefaultFeePercent.Value, 4, MidpointRounding.AwayFromZero) : null,
            DefaultFixedFee = request.DefaultFixedFee.HasValue ? FinancialLedgerCalculator.RoundMoney(request.DefaultFixedFee.Value, decimalPlaces) : null,
            Notes = TrimOrNull(request.Notes),
            SortOrder = nextOrder,
            IsActive = true
        };

        context.FinancialPockets.Add(pocket);
        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "FinancialPocket",
            pocket.Id,
            "FinancialPocketCreated",
            $"Created finance account '{pocket.Name}' ({pocket.PocketType})",
            cancellationToken: cancellationToken);

        return Results.Created($"/api/v1/finance/pockets/{pocket.Id}", new { pocket.Id });
    }

    private static async Task<IResult> UpdatePocketAsync(
        int id,
        [FromBody] UpdatePocketRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        CancellationToken cancellationToken)
    {
        var name = TrimOrNull(request.Name);
        if (name is null || name.Length > 120)
            return Validation(("name", "Account name is required and must be 120 characters or fewer."));

        if (!TryParseDefined(request.PocketType, out PocketType pocketType))
            return Validation(("pocketType", "Invalid account type."));

        var accountGroup = TrimOrNull(request.AccountGroup);
        var pocketErrors = ValidatePocketOptions(
            accountGroup,
            request.TargetFloatBalance,
            request.DefaultFeePercent,
            request.DefaultFixedFee,
            request.DefaultSettlementPocketId,
            selfPocketId: id);
        if (pocketErrors.Count > 0) return Validation(pocketErrors);

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var (_, decimalPlaces) = await TransactionLedgerService.GetShopCurrencyAsync(context, shopId, cancellationToken);
        var pocket = await context.FinancialPockets
            .FirstOrDefaultAsync(p => p.Id == id && p.ShopId == shopId, cancellationToken);
        if (pocket is null) return Results.NotFound();

        var duplicate = await context.FinancialPockets
            .AnyAsync(p => p.ShopId == shopId && p.Id != id && p.Name == name, cancellationToken);
        if (duplicate)
            return Validation(("name", "Another account with this name already exists."));

        if (request.DefaultSettlementPocketId.HasValue)
        {
            var settlementExists = await context.FinancialPockets
                .AnyAsync(p => p.Id == request.DefaultSettlementPocketId.Value && p.ShopId == shopId, cancellationToken);
            if (!settlementExists)
                return Validation(("defaultSettlementPocketId", "Default settlement account was not found."));
        }

        pocket.Name = name;
        pocket.PocketType = pocketType;
        pocket.AllowForSalesPayments = request.AllowForSalesPayments;
        pocket.OpeningBalance = FinancialLedgerCalculator.RoundMoney(request.OpeningBalance, decimalPlaces);
        pocket.AccountGroup = accountGroup;
        if (request.IsOperationalFloat.HasValue) pocket.IsOperationalFloat = request.IsOperationalFloat.Value;
        pocket.TargetFloatBalance = request.TargetFloatBalance.HasValue
            ? FinancialLedgerCalculator.RoundMoney(request.TargetFloatBalance.Value, decimalPlaces)
            : null;
        pocket.DefaultSettlementPocketId = request.DefaultSettlementPocketId;
        pocket.DefaultFeePercent = request.DefaultFeePercent.HasValue
            ? Math.Round(request.DefaultFeePercent.Value, 4, MidpointRounding.AwayFromZero)
            : null;
        pocket.DefaultFixedFee = request.DefaultFixedFee.HasValue
            ? FinancialLedgerCalculator.RoundMoney(request.DefaultFixedFee.Value, decimalPlaces)
            : null;
        pocket.Notes = TrimOrNull(request.Notes);
        if (request.SortOrder.HasValue) pocket.SortOrder = request.SortOrder.Value;
        if (request.IsActive.HasValue)
        {
            pocket.IsActive = request.IsActive.Value;
            pocket.ArchivedAt = request.IsActive.Value ? null : DateTimeOffset.UtcNow;
        }

        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "FinancialPocket",
            pocket.Id,
            "FinancialPocketUpdated",
            $"Updated finance account '{pocket.Name}'",
            cancellationToken: cancellationToken);

        return Results.NoContent();
    }

    private static List<(string Field, string Message)> ValidatePocketOptions(
        string? accountGroup,
        decimal? targetFloatBalance,
        decimal? defaultFeePercent,
        decimal? defaultFixedFee,
        int? defaultSettlementPocketId,
        int? selfPocketId)
    {
        var errors = new List<(string Field, string Message)>();
        if (accountGroup is not null && accountGroup.Length > 80)
            errors.Add(("accountGroup", "Account group must be 80 characters or fewer."));
        if (targetFloatBalance.HasValue && targetFloatBalance.Value < 0m)
            errors.Add(("targetFloatBalance", "Target float balance cannot be negative."));
        if (defaultFeePercent.HasValue && (defaultFeePercent.Value < 0m || defaultFeePercent.Value > 100m))
            errors.Add(("defaultFeePercent", "Default fee percent must be between 0 and 100."));
        if (defaultFixedFee.HasValue && defaultFixedFee.Value < 0m)
            errors.Add(("defaultFixedFee", "Default fixed fee cannot be negative."));
        if (defaultSettlementPocketId.HasValue && selfPocketId.HasValue && defaultSettlementPocketId.Value == selfPocketId.Value)
            errors.Add(("defaultSettlementPocketId", "Default settlement account must be different from the account itself."));
        return errors;
    }

    private static async Task<IResult> DeletePocketAsync(
        int id,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        CancellationToken cancellationToken)
    {
        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var pocket = await context.FinancialPockets
            .FirstOrDefaultAsync(p => p.Id == id && p.ShopId == shopId, cancellationToken);
        if (pocket is null) return Results.NotFound();

        var activePocketCount = await context.FinancialPockets
            .CountAsync(p => p.ShopId == shopId && p.IsActive, cancellationToken);
        if (pocket.IsActive && activePocketCount <= 1)
        {
            return Results.BadRequest("At least one active finance account must remain in the workspace.");
        }

        var hasTransactions = await context.FinancialTransactions
            .AnyAsync(t => t.ShopId == shopId && t.PocketId == id, cancellationToken)
            || await context.PaymentRecords.AnyAsync(r => r.ShopId == shopId && r.FinancialPocketId == id, cancellationToken)
            || await context.PayrollPayouts.AnyAsync(p => p.ShopId == shopId && p.PocketId == id, cancellationToken);

        if (hasTransactions)
        {
            pocket.IsActive = false;
            pocket.ArchivedAt = DateTimeOffset.UtcNow;
            await context.SaveChangesAsync(cancellationToken);

            await activityLogger.LogAsync(
                "FinancialPocket",
                pocket.Id,
                "FinancialPocketArchived",
                $"Archived finance account '{pocket.Name}' (has existing transaction history)",
                cancellationToken: cancellationToken);

            return Results.Ok(new { archived = true, deleted = false });
        }

        context.FinancialPockets.Remove(pocket);
        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "FinancialPocket",
            id,
            "FinancialPocketDeleted",
            $"Deleted unused finance account '{pocket.Name}'",
            cancellationToken: cancellationToken);

        return Results.Ok(new { archived = false, deleted = true });
    }

    private static async Task<IResult> RestorePocketAsync(
        int id,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        CancellationToken cancellationToken)
    {
        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var pocket = await context.FinancialPockets
            .FirstOrDefaultAsync(p => p.Id == id && p.ShopId == shopId, cancellationToken);
        if (pocket is null) return Results.NotFound();

        pocket.IsActive = true;
        pocket.ArchivedAt = null;
        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "FinancialPocket",
            pocket.Id,
            "FinancialPocketRestored",
            $"Restored finance account '{pocket.Name}'",
            cancellationToken: cancellationToken);

        return Results.NoContent();
    }

    // ─── Cost Categories ───────────────────────────────────────────────────────

    private static async Task<IResult> GetCostCategoriesAsync(
        bool? includeArchived,
        AppDbContext context,
        IShopContext shopContext,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var canRead = await HasAnyPermissionAsync(
            context,
            principal,
            shopId,
            [
                ApplicationPermissions.TransactionsRead,
                ApplicationPermissions.TransactionsWrite,
                ApplicationPermissions.TransactionsManage,
                ApplicationPermissions.AssetsWrite
            ],
            cancellationToken);
        if (!canRead) return Results.Forbid();

        var query = context.CostCategories
            .AsNoTracking()
            .Where(c => c.ShopId == shopId);
        if (!(includeArchived ?? false))
        {
            query = query.Where(c => c.IsActive);
        }

        var categories = await query
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);

        var counts = await context.FinancialTransactions
            .AsNoTracking()
            .Where(t => t.ShopId == shopId && t.CostCategoryId != null)
            .GroupBy(t => t.CostCategoryId!.Value)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Count, cancellationToken);

        var result = categories.Select(c => new CostCategoryDto(
            c.Id,
            c.Name,
            c.Code,
            c.Description,
            c.SortOrder,
            c.IsActive,
            counts.GetValueOrDefault(c.Id, 0),
            c.IsPostProfitAllocation)).ToList();

        return Results.Ok(result);
    }

    private static async Task<IResult> CreateCostCategoryAsync(
        [FromBody] CreateCostCategoryRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        CancellationToken cancellationToken)
    {
        var name = TrimOrNull(request.Name);
        if (name is null || name.Length > 120)
            return Validation(("name", "Category name is required and must be 120 characters or fewer."));

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var exists = await context.CostCategories
            .AnyAsync(c => c.ShopId == shopId && c.Name == name, cancellationToken);
        if (exists)
            return Validation(("name", "A cost category with this name already exists."));

        var nextOrder = request.SortOrder ?? ((await context.CostCategories
            .Where(c => c.ShopId == shopId)
            .MaxAsync(c => (int?)c.SortOrder, cancellationToken)) ?? 0) + 1;

        var category = new CostCategory
        {
            ShopId = shopId,
            Name = name,
            Code = TrimOrNull(request.Code)?.ToUpperInvariant(),
            Description = TrimOrNull(request.Description),
            SortOrder = nextOrder,
            IsActive = true,
            IsPostProfitAllocation = request.IsPostProfitAllocation
        };

        context.CostCategories.Add(category);
        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "CostCategory",
            category.Id,
            "CostCategoryCreated",
            $"Created cost category '{category.Name}'",
            cancellationToken: cancellationToken);

        return Results.Created($"/api/v1/finance/cost-categories/{category.Id}", new { category.Id });
    }

    private static async Task<IResult> UpdateCostCategoryAsync(
        int id,
        [FromBody] UpdateCostCategoryRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        CancellationToken cancellationToken)
    {
        var name = TrimOrNull(request.Name);
        if (name is null || name.Length > 120)
            return Validation(("name", "Category name is required and must be 120 characters or fewer."));

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var category = await context.CostCategories
            .FirstOrDefaultAsync(c => c.Id == id && c.ShopId == shopId, cancellationToken);
        if (category is null) return Results.NotFound();

        var duplicate = await context.CostCategories
            .AnyAsync(c => c.ShopId == shopId && c.Id != id && c.Name == name, cancellationToken);
        if (duplicate)
            return Validation(("name", "Another cost category with this name already exists."));

        category.Name = name;
        if (request.Code is not null) category.Code = TrimOrNull(request.Code)?.ToUpperInvariant();
        category.Description = TrimOrNull(request.Description);
        if (request.SortOrder.HasValue) category.SortOrder = request.SortOrder.Value;
        if (request.IsActive.HasValue) category.IsActive = request.IsActive.Value;
        if (request.IsPostProfitAllocation.HasValue) category.IsPostProfitAllocation = request.IsPostProfitAllocation.Value;

        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "CostCategory",
            category.Id,
            "CostCategoryUpdated",
            $"Updated cost category '{category.Name}'",
            cancellationToken: cancellationToken);

        return Results.NoContent();
    }

    private static async Task<IResult> DeleteCostCategoryAsync(
        int id,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        CancellationToken cancellationToken)
    {
        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var category = await context.CostCategories
            .FirstOrDefaultAsync(c => c.Id == id && c.ShopId == shopId, cancellationToken);
        if (category is null) return Results.NotFound();

        var inUse = await context.FinancialTransactions
            .AnyAsync(t => t.ShopId == shopId && t.CostCategoryId == id, cancellationToken);

        if (inUse)
        {
            category.IsActive = false;
            await context.SaveChangesAsync(cancellationToken);

            await activityLogger.LogAsync(
                "CostCategory",
                category.Id,
                "CostCategoryArchived",
                $"Archived cost category '{category.Name}' (referenced by transactions)",
                cancellationToken: cancellationToken);

            return Results.Ok(new { archived = true, deleted = false });
        }

        context.CostCategories.Remove(category);
        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "CostCategory",
            id,
            "CostCategoryDeleted",
            $"Deleted cost category '{category.Name}'",
            cancellationToken: cancellationToken);

        return Results.Ok(new { archived = false, deleted = true });
    }

    // ─── Balances & Ledger ─────────────────────────────────────────────────────

    private static async Task<IResult> GetBalancesAsync(
        bool? includeArchived,
        string? from,
        string? to,
        AppDbContext context,
        IShopContext shopContext,
        CancellationToken cancellationToken)
    {
        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        DateTimeOffset? fromOffset = null;
        DateTimeOffset? toExclusive = null;

        if (!string.IsNullOrWhiteSpace(from) || !string.IsNullOrWhiteSpace(to))
        {
            var shopTimeZone = await TransactionLedgerService.GetShopTimeZoneAsync(context, shopId, cancellationToken);
            if (!string.IsNullOrWhiteSpace(from) && DateOnly.TryParseExact(from, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fromDate))
            {
                fromOffset = ShopTimeZoneHelper.CreateShopDateTimeOffset(fromDate, TimeOnly.MinValue, shopTimeZone);
            }
            if (!string.IsNullOrWhiteSpace(to) && DateOnly.TryParseExact(to, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var toDate))
            {
                toExclusive = ShopTimeZoneHelper.CreateShopDateTimeOffset(toDate.AddDays(1), TimeOnly.MinValue, shopTimeZone);
            }
        }

        var summary = await TransactionLedgerService.GetPocketBalancesAsync(
            context,
            shopId,
            includeArchived ?? false,
            fromOffset,
            toExclusive,
            cancellationToken);
        return Results.Ok(summary);
    }

    private static async Task<IResult> GetTransactionsAsync(
        string? type,
        int? pocketId,
        int? costCategoryId,
        string? from,
        string? to,
        string? search,
        bool? includeVoided,
        bool? reconciled,
        string? sortOrder,
        int? page,
        int? pageSize,
        int? serviceTicketId,
        bool? unlinkedOnly,
        AppDbContext context,
        IShopContext shopContext,
        CancellationToken cancellationToken)
    {
        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var shopTimeZone = await TransactionLedgerService.GetShopTimeZoneAsync(context, shopId, cancellationToken);
        var (_, decimalPlaces) = await TransactionLedgerService.GetShopCurrencyAsync(context, shopId, cancellationToken);

        var query = context.FinancialTransactions
            .AsNoTracking()
            .Where(t => t.ShopId == shopId);

        if (!(includeVoided ?? false))
        {
            query = query.Where(t => !t.IsVoided);
        }

        if (!string.IsNullOrWhiteSpace(type))
        {
            var requestedTypes = type.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var parsedTypes = new List<FinancialTransactionType>();
            foreach (var raw in requestedTypes)
            {
                if (TryParseDefined(raw, out FinancialTransactionType parsed))
                {
                    parsedTypes.Add(parsed);
                }
            }

            if (parsedTypes.Count > 0)
            {
                query = query.Where(t => parsedTypes.Contains(t.Type));
            }
        }

        if (pocketId.HasValue)
        {
            query = query.Where(t => t.PocketId == pocketId.Value);
        }

        if (costCategoryId.HasValue)
        {
            query = query.Where(t => t.CostCategoryId == costCategoryId.Value);
        }

        if (reconciled.HasValue)
        {
            query = query.Where(t => t.IsReconciled == reconciled.Value);
        }

        if (serviceTicketId.HasValue)
        {
            query = query.Where(t => t.ServiceTicketId == serviceTicketId.Value);
        }

        if (unlinkedOnly == true)
        {
            query = query.Where(t => t.ServiceTicketId == null && t.PaymentRecordId == null);
        }

        DateTimeOffset? fromOffset = null;
        if (!string.IsNullOrWhiteSpace(from) && DateOnly.TryParseExact(from, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fromDate))
        {
            fromOffset = ShopTimeZoneHelper.CreateShopDateTimeOffset(fromDate, TimeOnly.MinValue, shopTimeZone);
            query = query.Where(t => t.TransactionDate >= fromOffset.Value);
        }

        if (!string.IsNullOrWhiteSpace(to) && DateOnly.TryParseExact(to, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var toDate))
        {
            var toExclusive = ShopTimeZoneHelper.CreateShopDateTimeOffset(toDate.AddDays(1), TimeOnly.MinValue, shopTimeZone);
            query = query.Where(t => t.TransactionDate < toExclusive);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(t =>
                t.TransactionNumber.Contains(term) ||
                (t.ReferenceNumber != null && t.ReferenceNumber.Contains(term)) ||
                (t.ExternalReference != null && t.ExternalReference.Contains(term)) ||
                (t.CounterpartyName != null && t.CounterpartyName.Contains(term)) ||
                (t.Customer != null && t.Customer.FullName.Contains(term)) ||
                (t.ServiceTicket != null && t.ServiceTicket.TicketNumber.Contains(term)) ||
                (t.Notes != null && t.Notes.Contains(term)));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var nonVoidedSummary = await query
            .Where(t => !t.IsVoided)
            .GroupBy(t => t.Direction)
            .Select(g => new { Direction = g.Key, Total = g.Sum(x => x.Amount) })
            .ToListAsync(cancellationToken);
        var totalIn = FinancialLedgerCalculator.RoundMoney(nonVoidedSummary.Where(x => x.Direction == FinancialDirection.In).Sum(x => x.Total), decimalPlaces);
        var totalOut = FinancialLedgerCalculator.RoundMoney(nonVoidedSummary.Where(x => x.Direction == FinancialDirection.Out).Sum(x => x.Total), decimalPlaces);

        var currentPage = Math.Max(1, page ?? 1);
        var currentPageSize = Math.Clamp(pageSize ?? 30, 1, 200);
        var isAscending = string.Equals(sortOrder, "asc", StringComparison.OrdinalIgnoreCase);

        var orderedQuery = isAscending
            ? query.OrderBy(t => t.TransactionDate).ThenBy(t => t.Id)
            : query.OrderByDescending(t => t.TransactionDate).ThenByDescending(t => t.Id);

        var rows = await orderedQuery
            .Skip((currentPage - 1) * currentPageSize)
            .Take(currentPageSize)
            .Select(t => new TransactionListItemDto(
                t.Id,
                t.TransactionNumber,
                t.Type.ToString(),
                t.Direction.ToString(),
                t.PocketId,
                t.Pocket.Name,
                t.Pocket.PocketType.ToString(),
                t.SubtotalAmount,
                t.DiscountAmount,
                t.ShippingAmount,
                t.Amount,
                t.TransactionDate,
                t.ReferenceNumber,
                t.CounterpartyName,
                t.Notes,
                t.ServiceTicketId,
                t.ServiceTicket != null ? t.ServiceTicket.TicketNumber : null,
                t.CustomerId,
                t.Customer != null ? t.Customer.FullName : null,
                t.CostCategoryId,
                t.CostCategory != null ? t.CostCategory.Name : null,
                t.AssetId,
                t.Asset != null ? t.Asset.AssetTag : null,
                t.PayrollPayoutId,
                t.TransferGroupKey,
                t.Items.Count,
                t.CreatedByUser == null
                    ? "System"
                    : ((t.CreatedByUser.FirstName + " " + t.CreatedByUser.LastName).Trim() != ""
                        ? (t.CreatedByUser.FirstName + " " + t.CreatedByUser.LastName).Trim()
                        : (t.CreatedByUser.Email ?? "System")),
                t.CreatedAt,
                t.IsVoided,
                t.VoidedAt,
                t.VoidedByUser == null
                    ? null
                    : ((t.VoidedByUser.FirstName + " " + t.VoidedByUser.LastName).Trim() != ""
                        ? (t.VoidedByUser.FirstName + " " + t.VoidedByUser.LastName).Trim()
                        : t.VoidedByUser.Email),
                t.VoidReason,
                t.IsReconciled,
                t.ReconciledAt,
                t.ReconciledByUser == null
                    ? null
                    : ((t.ReconciledByUser.FirstName + " " + t.ReconciledByUser.LastName).Trim() != ""
                        ? (t.ReconciledByUser.FirstName + " " + t.ReconciledByUser.LastName).Trim()
                        : t.ReconciledByUser.Email),
                t.ExternalReference,
                null,
                t.DistributionRunId,
                t.DistributionOwnerId,
                t.TaxRateId,
                t.TaxRateNameSnapshot,
                t.TaxRatePercent,
                t.TaxCalculationMode.ToString(),
                t.TaxAmount,
                t.NetAmount == 0m && t.TaxAmount == 0m ? t.Amount : t.NetAmount,
                t.ServiceTicket != null && t.ServiceTicket.DeletedAt != null))
            .ToListAsync(cancellationToken);

        var runningBalanceAvailable = pocketId.HasValue
            && string.IsNullOrWhiteSpace(type)
            && !costCategoryId.HasValue
            && string.IsNullOrWhiteSpace(search)
            && !reconciled.HasValue;

        if (runningBalanceAvailable && rows.Count > 0)
        {
            var nonVoidedChrono = rows
                .Where(r => !r.IsVoided)
                .OrderBy(r => r.TransactionDate)
                .ThenBy(r => r.Id)
                .ToList();

            if (nonVoidedChrono.Count > 0)
            {
                var opening = await context.FinancialPockets
                    .AsNoTracking()
                    .Where(p => p.ShopId == shopId && p.Id == pocketId!.Value)
                    .Select(p => p.OpeningBalance)
                    .FirstOrDefaultAsync(cancellationToken);

                var earliest = nonVoidedChrono[0];
                var priorSums = await context.FinancialTransactions
                    .AsNoTracking()
                    .Where(t => t.ShopId == shopId
                        && t.PocketId == pocketId!.Value
                        && !t.IsVoided
                        && (t.TransactionDate < earliest.TransactionDate
                            || (t.TransactionDate == earliest.TransactionDate && t.Id < earliest.Id)))
                    .GroupBy(t => t.Direction)
                    .Select(g => new { Direction = g.Key, Total = g.Sum(x => x.Amount) })
                    .ToListAsync(cancellationToken);

                var priorIn = priorSums.Where(s => s.Direction == FinancialDirection.In).Sum(s => s.Total);
                var priorOut = priorSums.Where(s => s.Direction == FinancialDirection.Out).Sum(s => s.Total);
                var running = FinancialLedgerCalculator.RoundMoney(opening + priorIn - priorOut, decimalPlaces);

                var runningMap = new Dictionary<int, decimal>(nonVoidedChrono.Count);
                foreach (var item in nonVoidedChrono)
                {
                    var dir = string.Equals(item.Direction, nameof(FinancialDirection.In), StringComparison.OrdinalIgnoreCase)
                        ? FinancialDirection.In
                        : FinancialDirection.Out;
                    running = FinancialLedgerCalculator.RoundMoney(running + FinancialLedgerCalculator.ComputeBalanceDelta(dir, item.Amount, decimalPlaces), decimalPlaces);
                    runningMap[item.Id] = running;
                }

                rows = rows
                    .Select(r => runningMap.TryGetValue(r.Id, out var bal)
                        ? r with { RunningBalance = bal }
                        : r)
                    .ToList();
            }
        }

        return Results.Ok(new TransactionPageDto(rows, totalCount, currentPage, currentPageSize, totalIn, totalOut, runningBalanceAvailable));
    }

    private static async Task<IResult> GetTransactionByIdAsync(
        int id,
        AppDbContext context,
        IShopContext shopContext,
        CancellationToken cancellationToken)
    {
        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var dto = await LoadTransactionDetailAsync(context, shopId, id, cancellationToken);
        return dto is null ? Results.NotFound() : Results.Ok(dto);
    }

    private static async Task<IResult> GetTransactionPrintDefaultsAsync(
        AppDbContext context,
        IShopContext shopContext,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var hasAccess = await HasAnyPermissionAsync(
            context,
            principal,
            shopId,
            [
                ApplicationPermissions.TransactionsRead,
                ApplicationPermissions.TransactionsWrite,
                ApplicationPermissions.TransactionsManage
            ],
            cancellationToken);
        if (!hasAccess) return Results.Forbid();

        var printSettings = await PrintTemplateSettingsEndpoints.ReadSettingsAsync(context, shopContext, cancellationToken);
        return Results.Ok(new TransactionPrintDefaultsDto(
            printSettings.DefaultPaperFormat,
            printSettings.ShowPhoneNumber,
            printSettings.ShowTaxBreakdown,
            printSettings.ShowTaxRegistrationNumber));
    }

    private static async Task<IResult> GetTransactionReceiptAsync(
        int id,
        AppDbContext context,
        IShopContext shopContext,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var hasAccess = await HasAnyPermissionAsync(
            context,
            principal,
            shopId,
            [
                ApplicationPermissions.TransactionsRead,
                ApplicationPermissions.TransactionsWrite,
                ApplicationPermissions.TransactionsManage
            ],
            cancellationToken);
        if (!hasAccess) return Results.Forbid();

        var tx = await context.FinancialTransactions
            .AsNoTracking()
            .Include(t => t.Pocket)
            .Include(t => t.Customer)
            .Include(t => t.CreatedByUser)
            .Include(t => t.Items)
                .ThenInclude(i => i.InventoryItem)
            .FirstOrDefaultAsync(t => t.Id == id && t.ShopId == shopId, cancellationToken);

        if (tx is null) return Results.NotFound();

        if (tx.Type is not (FinancialTransactionType.StandaloneSale or FinancialTransactionType.SaleRefund))
            return Validation(("type", "Receipt is only available for standalone sales and sale refunds."));

        var shopSettings = await GetShopProfileSettings.ReadSettingsAsync(context, shopContext, cancellationToken);
        var printSettings = await PrintTemplateSettingsEndpoints.ReadSettingsAsync(context, shopContext, cancellationToken);

        var items = tx.Items
            .OrderBy(i => i.Id)
            .Select(i => new SaleReceiptItemDto(
                i.Id,
                i.InventoryItem?.Sku,
                i.Description,
                i.Quantity,
                i.UnitPrice,
                i.LineTotal,
                i.IsTaxExempt))
            .ToList();

        var dto = new SaleReceiptDto(
            tx.Id,
            tx.TransactionNumber,
            tx.Type.ToString(),
            tx.TransactionDate,
            tx.Customer?.FullName ?? tx.CounterpartyName,
            tx.Customer?.PhoneNumber,
            tx.Pocket.Name,
            tx.Pocket.PocketType.ToString(),
            tx.ReferenceNumber,
            tx.Notes,
            TransactionLedgerService.FormatUserName(tx.CreatedByUser),
            tx.SubtotalAmount,
            tx.DiscountAmount,
            tx.ShippingAmount,
            tx.Amount,
            tx.IsVoided,
            tx.VoidReason,
            tx.VoidedAt,
            items,
            shopSettings.ShopName,
            shopSettings.LogoUrl,
            shopSettings.PhoneNumber,
            shopSettings.WhatsAppNumber,
            shopSettings.Address,
            shopSettings.ReceiptFooter,
            shopSettings.CurrencyCode,
            printSettings.ShowPhoneNumber,
            printSettings.DefaultPaperFormat,
            tx.TaxRateNameSnapshot,
            tx.TaxRatePercent,
            tx.TaxCalculationMode.ToString(),
            tx.TaxAmount,
            tx.NetAmount == 0m && tx.TaxAmount == 0m ? tx.Amount : tx.NetAmount,
            shopSettings.TaxRegistrationNumber,
            shopSettings.CountryCode,
            printSettings.ShowTaxBreakdown,
            printSettings.ShowTaxRegistrationNumber,
            shopSettings.MaskPhoneCountryCode,
            shopSettings.MaskWhatsAppCountryCode);

        return Results.Ok(dto);
    }

    // ─── Create Standalone Sale & Sale Refund ──────────────────────────────────

    private static async Task<IResult> CreateStandaloneSaleAsync(
        [FromBody] CreateStandaloneSaleRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var errors = new List<(string Field, string Message)>();
        if (request.Items is null || request.Items.Count == 0)
            errors.Add(("items", "At least one sale item is required."));
        if (request.DiscountAmount < 0m)
            errors.Add(("discountAmount", "Discount cannot be negative."));

        var txDate = request.TransactionDate ?? DateTimeOffset.UtcNow;
        if (txDate > DateTimeOffset.UtcNow.AddDays(1))
            errors.Add(("transactionDate", "Transaction date cannot be in the future."));

        if (request.Items is not null)
        {
            for (var i = 0; i < request.Items.Count; i++)
            {
                var line = request.Items[i];
                if (line.Quantity <= 0m) errors.Add(($"items[{i}].quantity", "Quantity must be greater than zero."));
                if (line.UnitPrice < 0m) errors.Add(($"items[{i}].unitPrice", "Unit price cannot be negative."));
                if (!line.InventoryItemId.HasValue && string.IsNullOrWhiteSpace(line.Description))
                    errors.Add(($"items[{i}].description", "Description is required for custom items."));
            }
        }

        if (errors.Count > 0) return Validation(errors);

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var (_, decimalPlaces) = await TransactionLedgerService.GetShopCurrencyAsync(context, shopId, cancellationToken);
        var closedError = await TransactionLedgerService.CheckMonthClosedErrorAsync(context, shopId, txDate, cancellationToken);
        if (closedError is not null) return Results.BadRequest(closedError);

        var pocket = await context.FinancialPockets
            .FirstOrDefaultAsync(p => p.Id == request.PocketId && p.ShopId == shopId && p.IsActive, cancellationToken);
        if (pocket is null) return Validation(("pocketId", "Selected account was not found or is archived."));
        if (!pocket.AllowForSalesPayments)
            return Validation(("pocketId", "This account is not enabled for sales payments."));

        TaxRate? taxRate = null;
        if (request.TaxRateId is > 0)
        {
            taxRate = await context.TaxRates
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == request.TaxRateId.Value && t.ShopId == shopId && t.IsActive, cancellationToken);
            if (taxRate is null)
                return Validation(("taxRateId", "Selected tax rate was not found or is inactive."));
        }

        var calcMode = string.Equals(request.TaxCalculationMode?.Trim(), nameof(TaxCalculationMode.Inclusive), StringComparison.OrdinalIgnoreCase)
            ? TaxCalculationMode.Inclusive
            : TaxCalculationMode.Exclusive;

        string? counterparty = TrimOrNull(request.CustomerName);
        if (request.CustomerId.HasValue)
        {
            var customer = await context.Customers
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == request.CustomerId.Value && c.ShopId == shopId && c.DeletedAt == null, cancellationToken);
            if (customer is null) return Validation(("customerId", "Selected customer was not found."));
            counterparty ??= customer.FullName;
        }

        if (request.ServiceTicketId.HasValue)
        {
            var ticketExists = await context.ServiceTickets
                .AsNoTracking()
                .AnyAsync(t => t.Id == request.ServiceTicketId.Value && t.ShopId == shopId && t.DeletedAt == null, cancellationToken);
            if (!ticketExists) return Validation(("serviceTicketId", "Selected service ticket was not found."));
        }

        var actorUserId = GetUserId(principal);
        await using var dbTx = await context.Database.BeginTransactionAsync(cancellationToken);

        var txNumber = await TransactionLedgerService.GenerateTransactionNumberAsync(context, shopId, txDate, cancellationToken: cancellationToken);
        var tx = new FinancialTransaction
        {
            ShopId = shopId,
            TransactionNumber = txNumber,
            Type = FinancialTransactionType.StandaloneSale,
            Direction = FinancialDirection.In,
            PocketId = pocket.Id,
            CustomerId = request.CustomerId,
            ServiceTicketId = request.ServiceTicketId,
            CounterpartyName = counterparty ?? "Walk-in Customer",
            ReferenceNumber = TrimOrNull(request.ReferenceNumber),
            Notes = TrimOrNull(request.Notes),
            TransactionDate = txDate,
            CreatedByUserId = actorUserId
        };

        var taxLineInputs = new List<TaxLineInput>(request.Items!.Count);
        var inventoryIds = request.Items!.Where(i => i.InventoryItemId.HasValue).Select(i => i.InventoryItemId!.Value).Distinct().ToList();
        var inventoryMap = inventoryIds.Count == 0
            ? new Dictionary<int, InventoryItem>()
            : await context.InventoryItems
                .Where(item => item.ShopId == shopId && inventoryIds.Contains(item.Id))
                .ToDictionaryAsync(item => item.Id, cancellationToken);

        foreach (var line in request.Items!)
        {
            var qty = FinancialLedgerCalculator.RoundMoney(line.Quantity, 2);
            var unitPrice = FinancialLedgerCalculator.RoundMoney(line.UnitPrice, decimalPlaces);
            var lineTotal = FinancialLedgerCalculator.RoundMoney(qty * unitPrice, decimalPlaces);
            taxLineInputs.Add(new TaxLineInput(lineTotal, line.IsTaxExempt));

            InventoryMovement? movement = null;
            decimal? costSnapshot = null;
            var description = TrimOrNull(line.Description);

            if (line.InventoryItemId.HasValue)
            {
                if (!inventoryMap.TryGetValue(line.InventoryItemId.Value, out var invItem))
                    return Validation(("items", $"Inventory item #{line.InventoryItemId.Value} was not found."));

                var available = invItem.OnHandQuantity - invItem.ReservedQuantity;
                if (available < qty)
                    return Results.BadRequest($"Insufficient available stock for '{invItem.Name}'. Available: {available:0.##}, requested: {qty:0.##}.");

                invItem.OnHandQuantity -= qty;
                invItem.StockVersion++;
                costSnapshot = invItem.CostPrice;
                description ??= $"{invItem.Sku} - {invItem.Name}";

                movement = new InventoryMovement
                {
                    ShopId = shopId,
                    InventoryItemId = invItem.Id,
                    Type = InventoryMovementType.DirectSale,
                    Quantity = qty,
                    UnitCost = invItem.CostPrice,
                    Reason = $"Standalone Sale {txNumber}",
                    FinancialTransaction = tx,
                    CreatedAt = DateTimeOffset.UtcNow
                };
                context.InventoryMovements.Add(movement);
            }

            tx.Items.Add(new FinancialTransactionItem
            {
                ShopId = shopId,
                InventoryItemId = line.InventoryItemId,
                InventoryMovement = movement,
                Description = description ?? "Sale Item",
                Quantity = qty,
                UnitPrice = unitPrice,
                LineTotal = lineTotal,
                CostPriceSnapshot = costSnapshot,
                IsTaxExempt = line.IsTaxExempt,
                TaxAmount = 0m
            });
        }

        var discount = FinancialLedgerCalculator.RoundMoney(request.DiscountAmount, decimalPlaces);
        var ratePercent = taxRate?.RatePercent ?? 0m;
        var taxResult = TaxCalculator.CalculateDocumentTax(taxLineInputs, discount, ratePercent, calcMode, decimalPlaces);

        if (taxResult.GrossAmount <= 0m)
            return Validation(("discountAmount", "Net sale total must be greater than zero."));

        tx.SubtotalAmount = taxResult.SubtotalAmount;
        tx.DiscountAmount = discount;
        tx.ShippingAmount = 0m;
        tx.TaxRateId = taxRate?.Id;
        tx.TaxRateNameSnapshot = taxRate?.Name;
        tx.TaxRatePercent = ratePercent;
        tx.TaxCalculationMode = calcMode;
        tx.TaxAmount = taxResult.TaxAmount;
        tx.NetAmount = taxResult.NetAmount;
        tx.Amount = taxResult.GrossAmount;

        context.FinancialTransactions.Add(tx);
        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "FinancialTransaction",
            tx.Id,
            "StandaloneSaleRecorded",
            $"Recorded standalone sale {tx.TransactionNumber} ({tx.Amount:0.##}) into {pocket.Name}",
            tx.Notes,
            cancellationToken: cancellationToken);

        await dbTx.CommitAsync(cancellationToken);

        var detail = await LoadTransactionDetailAsync(context, shopId, tx.Id, cancellationToken);
        return Results.Created($"/api/v1/finance/{tx.Id}", detail);
    }

    private static async Task<IResult> CreateSaleRefundAsync(
        [FromBody] CreateSaleRefundRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var errors = new List<(string Field, string Message)>();
        if (request.Amount <= 0m) errors.Add(("amount", "Refund amount must be greater than zero."));
        var txDate = request.TransactionDate ?? DateTimeOffset.UtcNow;
        if (txDate > DateTimeOffset.UtcNow.AddDays(1))
            errors.Add(("transactionDate", "Transaction date cannot be in the future."));
        if (errors.Count > 0) return Validation(errors);

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var (_, decimalPlaces) = await TransactionLedgerService.GetShopCurrencyAsync(context, shopId, cancellationToken);
        var closedError = await TransactionLedgerService.CheckMonthClosedErrorAsync(context, shopId, txDate, cancellationToken);
        if (closedError is not null) return Results.BadRequest(closedError);

        var pocket = await context.FinancialPockets
            .FirstOrDefaultAsync(p => p.Id == request.PocketId && p.ShopId == shopId && p.IsActive, cancellationToken);
        if (pocket is null) return Validation(("pocketId", "Selected account was not found or is archived."));

        FinancialTransaction? originalSale = null;
        if (request.OriginalSaleTransactionId.HasValue)
        {
            originalSale = await context.FinancialTransactions
                .Include(t => t.Items)
                .FirstOrDefaultAsync(t => t.Id == request.OriginalSaleTransactionId.Value
                    && t.ShopId == shopId
                    && t.Type == FinancialTransactionType.StandaloneSale
                    && !t.IsVoided, cancellationToken);
            if (originalSale is null)
                return Validation(("originalSaleTransactionId", "Original standalone sale was not found or is voided."));
        }

        var actorUserId = GetUserId(principal);
        var amount = FinancialLedgerCalculator.RoundMoney(request.Amount, decimalPlaces);
        decimal taxAmount = 0m;
        decimal netAmount = amount;
        if (originalSale is not null && originalSale.TaxAmount > 0m && originalSale.Amount > 0m)
        {
            taxAmount = FinancialLedgerCalculator.RoundMoney(amount * originalSale.TaxAmount / originalSale.Amount, decimalPlaces);
            taxAmount = Math.Clamp(taxAmount, 0m, amount);
            netAmount = FinancialLedgerCalculator.RoundMoney(amount - taxAmount, decimalPlaces);
        }

        await using var dbTx = await context.Database.BeginTransactionAsync(cancellationToken);
        var txNumber = await TransactionLedgerService.GenerateTransactionNumberAsync(context, shopId, txDate, cancellationToken: cancellationToken);

        var tx = new FinancialTransaction
        {
            ShopId = shopId,
            TransactionNumber = txNumber,
            Type = FinancialTransactionType.SaleRefund,
            Direction = FinancialDirection.Out,
            PocketId = pocket.Id,
            CustomerId = request.CustomerId ?? originalSale?.CustomerId,
            CounterpartyName = TrimOrNull(request.CustomerName) ?? originalSale?.CounterpartyName ?? "Walk-in Customer",
            ReferenceNumber = TrimOrNull(request.ReferenceNumber) ?? originalSale?.TransactionNumber,
            Notes = TrimOrNull(request.Notes) ?? (originalSale is not null ? $"Refund for {originalSale.TransactionNumber}" : "Sale refund"),
            SubtotalAmount = netAmount,
            DiscountAmount = 0m,
            ShippingAmount = 0m,
            TaxRateId = originalSale?.TaxRateId,
            TaxRateNameSnapshot = originalSale?.TaxRateNameSnapshot,
            TaxRatePercent = originalSale?.TaxRatePercent ?? 0m,
            TaxCalculationMode = originalSale?.TaxCalculationMode ?? TaxCalculationMode.Exclusive,
            TaxAmount = taxAmount,
            NetAmount = netAmount,
            Amount = amount,
            TransactionDate = txDate,
            CreatedByUserId = actorUserId
        };

        if (request.ReturnInventoryItems && originalSale is not null)
        {
            var invIds = originalSale.Items.Where(i => i.InventoryItemId.HasValue).Select(i => i.InventoryItemId!.Value).Distinct().ToList();
            if (invIds.Count > 0)
            {
                var invMap = await context.InventoryItems
                    .Where(i => i.ShopId == shopId && invIds.Contains(i.Id))
                    .ToDictionaryAsync(i => i.Id, cancellationToken);

                foreach (var item in originalSale.Items)
                {
                    InventoryMovement? returnMovement = null;
                    if (item.InventoryItemId.HasValue && invMap.TryGetValue(item.InventoryItemId.Value, out var invItem))
                    {
                        invItem.OnHandQuantity += item.Quantity;
                        invItem.StockVersion++;
                        returnMovement = new InventoryMovement
                        {
                            ShopId = shopId,
                            InventoryItemId = invItem.Id,
                            Type = InventoryMovementType.DirectSaleReturn,
                            Quantity = item.Quantity,
                            UnitCost = item.CostPriceSnapshot ?? invItem.CostPrice,
                            Reason = $"Sale Refund {txNumber}",
                            FinancialTransaction = tx,
                            CreatedAt = DateTimeOffset.UtcNow
                        };
                        context.InventoryMovements.Add(returnMovement);
                    }

                    tx.Items.Add(new FinancialTransactionItem
                    {
                        ShopId = shopId,
                        InventoryItemId = item.InventoryItemId,
                        InventoryMovement = returnMovement,
                        Description = item.Description,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        LineTotal = item.LineTotal,
                        CostPriceSnapshot = item.CostPriceSnapshot,
                        IsTaxExempt = item.IsTaxExempt
                    });
                }
            }
        }

        context.FinancialTransactions.Add(tx);
        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "FinancialTransaction",
            tx.Id,
            "SaleRefundRecorded",
            $"Recorded sale refund {tx.TransactionNumber} ({tx.Amount:0.##}) from {pocket.Name}",
            tx.Notes,
            cancellationToken: cancellationToken);

        await dbTx.CommitAsync(cancellationToken);
        return Results.Created($"/api/v1/finance/{tx.Id}", await LoadTransactionDetailAsync(context, shopId, tx.Id, cancellationToken));
    }

    // ─── Create Purchase ───────────────────────────────────────────────────────

    private static async Task<IResult> CreatePurchaseAsync(
        [FromBody] CreatePurchaseRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var errors = new List<(string Field, string Message)>();
        if (request.Items is null || request.Items.Count == 0)
            errors.Add(("items", "At least one purchase item is required."));
        if (request.DiscountAmount < 0m)
            errors.Add(("discountAmount", "Discount cannot be negative."));
        if (request.ShippingAmount < 0m)
            errors.Add(("shippingAmount", "Shipping cost cannot be negative."));

        var txDate = request.TransactionDate ?? DateTimeOffset.UtcNow;
        if (txDate > DateTimeOffset.UtcNow.AddDays(1))
            errors.Add(("transactionDate", "Transaction date cannot be in the future."));

        if (request.Items is not null)
        {
            for (var i = 0; i < request.Items.Count; i++)
            {
                var line = request.Items[i];
                if (line.Quantity <= 0m) errors.Add(($"items[{i}].quantity", "Quantity must be greater than zero."));
                if (line.UnitCost < 0m) errors.Add(($"items[{i}].unitCost", "Unit cost cannot be negative."));
                if (!line.InventoryItemId.HasValue && string.IsNullOrWhiteSpace(line.Description))
                    errors.Add(($"items[{i}].description", "Description is required for non-inventory items."));
            }
        }

        if (errors.Count > 0) return Validation(errors);

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var (_, decimalPlaces) = await TransactionLedgerService.GetShopCurrencyAsync(context, shopId, cancellationToken);
        var closedError = await TransactionLedgerService.CheckMonthClosedErrorAsync(context, shopId, txDate, cancellationToken);
        if (closedError is not null) return Results.BadRequest(closedError);

        var pocket = await context.FinancialPockets
            .FirstOrDefaultAsync(p => p.Id == request.PocketId && p.ShopId == shopId && p.IsActive, cancellationToken);
        if (pocket is null) return Validation(("pocketId", "Selected account was not found or is archived."));

        TaxRate? taxRate = null;
        if (request.TaxRateId is > 0)
        {
            taxRate = await context.TaxRates
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == request.TaxRateId.Value && t.ShopId == shopId && t.IsActive, cancellationToken);
            if (taxRate is null)
                return Validation(("taxRateId", "Selected tax rate was not found or is inactive."));
        }

        var calcMode = string.Equals(request.TaxCalculationMode?.Trim(), nameof(TaxCalculationMode.Inclusive), StringComparison.OrdinalIgnoreCase)
            ? TaxCalculationMode.Inclusive
            : TaxCalculationMode.Exclusive;

        if (request.ServiceTicketId.HasValue)
        {
            var ticketExists = await context.ServiceTickets
                .AsNoTracking()
                .AnyAsync(t => t.Id == request.ServiceTicketId.Value && t.ShopId == shopId && t.DeletedAt == null, cancellationToken);
            if (!ticketExists) return Validation(("serviceTicketId", "Selected service ticket was not found."));
        }

        var actorUserId = GetUserId(principal);
        await using var dbTx = await context.Database.BeginTransactionAsync(cancellationToken);

        var txNumber = await TransactionLedgerService.GenerateTransactionNumberAsync(context, shopId, txDate, cancellationToken: cancellationToken);
        var supplier = TrimOrNull(request.SupplierName);
        var invoice = TrimOrNull(request.InvoiceNumber);

        var tx = new FinancialTransaction
        {
            ShopId = shopId,
            TransactionNumber = txNumber,
            Type = FinancialTransactionType.Purchase,
            Direction = FinancialDirection.Out,
            PocketId = pocket.Id,
            ServiceTicketId = request.ServiceTicketId,
            CounterpartyName = supplier,
            ReferenceNumber = invoice,
            Notes = TrimOrNull(request.Notes),
            TransactionDate = txDate,
            CreatedByUserId = actorUserId
        };

        var taxLineInputs = new List<TaxLineInput>(request.Items!.Count);
        var inventoryIds = request.Items!.Where(i => i.InventoryItemId.HasValue).Select(i => i.InventoryItemId!.Value).Distinct().ToList();
        var inventoryMap = inventoryIds.Count == 0
            ? new Dictionary<int, InventoryItem>()
            : await context.InventoryItems
                .Where(item => item.ShopId == shopId && inventoryIds.Contains(item.Id))
                .ToDictionaryAsync(item => item.Id, cancellationToken);

        foreach (var line in request.Items!)
        {
            var qty = FinancialLedgerCalculator.RoundMoney(line.Quantity, 2);
            var unitCost = FinancialLedgerCalculator.RoundMoney(line.UnitCost, decimalPlaces);
            var lineTotal = FinancialLedgerCalculator.RoundMoney(qty * unitCost, decimalPlaces);
            taxLineInputs.Add(new TaxLineInput(lineTotal, line.IsTaxExempt));

            InventoryMovement? movement = null;
            var description = TrimOrNull(line.Description);

            if (line.InventoryItemId.HasValue)
            {
                if (!inventoryMap.TryGetValue(line.InventoryItemId.Value, out var invItem))
                    return Validation(("items", $"Inventory item #{line.InventoryItemId.Value} was not found."));

                if (line.UpdateCostPrice && unitCost > 0m)
                {
                    invItem.CostPrice = FinancialLedgerCalculator.ComputeWeightedAverageCost(
                        invItem.OnHandQuantity,
                        invItem.CostPrice,
                        qty,
                        unitCost,
                        decimalPlaces);
                    invItem.PurchasePrice = unitCost;
                }

                invItem.OnHandQuantity += qty;
                invItem.StockVersion++;
                if (supplier is not null && string.IsNullOrWhiteSpace(invItem.SupplierName))
                {
                    invItem.SupplierName = supplier;
                }

                description ??= $"{invItem.Sku} - {invItem.Name}";
                movement = new InventoryMovement
                {
                    ShopId = shopId,
                    InventoryItemId = invItem.Id,
                    Type = InventoryMovementType.StockIn,
                    Quantity = qty,
                    UnitCost = unitCost,
                    Reason = $"Purchase {txNumber}" + (invoice is not null ? $" ({invoice})" : string.Empty),
                    FinancialTransaction = tx,
                    CreatedAt = DateTimeOffset.UtcNow
                };
                context.InventoryMovements.Add(movement);
            }

            tx.Items.Add(new FinancialTransactionItem
            {
                ShopId = shopId,
                InventoryItemId = line.InventoryItemId,
                InventoryMovement = movement,
                Description = description ?? "Purchase Item",
                Quantity = qty,
                UnitPrice = unitCost,
                LineTotal = lineTotal,
                CostPriceSnapshot = unitCost,
                IsTaxExempt = line.IsTaxExempt,
                TaxAmount = 0m
            });
        }

        var discount = FinancialLedgerCalculator.RoundMoney(request.DiscountAmount, decimalPlaces);
        var shipping = FinancialLedgerCalculator.RoundMoney(request.ShippingAmount, decimalPlaces);
        var ratePercent = taxRate?.RatePercent ?? 0m;
        var taxResult = TaxCalculator.CalculateDocumentTax(taxLineInputs, discount, ratePercent, calcMode, decimalPlaces);

        var finalGross = FinancialLedgerCalculator.RoundMoney(taxResult.GrossAmount + shipping, decimalPlaces);
        var finalNet = FinancialLedgerCalculator.RoundMoney(taxResult.NetAmount + shipping, decimalPlaces);
        if (finalGross <= 0m)
            return Validation(("items", "Total purchase amount must be greater than zero."));

        tx.SubtotalAmount = taxResult.SubtotalAmount;
        tx.DiscountAmount = discount;
        tx.ShippingAmount = shipping;
        tx.TaxRateId = taxRate?.Id;
        tx.TaxRateNameSnapshot = taxRate?.Name;
        tx.TaxRatePercent = ratePercent;
        tx.TaxCalculationMode = calcMode;
        tx.TaxAmount = taxResult.TaxAmount;
        tx.NetAmount = finalNet;
        tx.Amount = finalGross;

        context.FinancialTransactions.Add(tx);
        await context.SaveChangesAsync(cancellationToken);

        var resultingBalance = await TransactionLedgerService.GetCurrentPocketBalanceAsync(context, shopId, pocket.Id, cancellationToken);

        await activityLogger.LogAsync(
            "FinancialTransaction",
            tx.Id,
            "PurchaseRecorded",
            $"Recorded purchase {tx.TransactionNumber} ({tx.Amount:0.##}) from {pocket.Name}",
            tx.Notes,
            cancellationToken: cancellationToken);

        await dbTx.CommitAsync(cancellationToken);

        var detail = await LoadTransactionDetailAsync(context, shopId, tx.Id, cancellationToken);
        return Results.Created(
            $"/api/v1/finance/{tx.Id}",
            detail! with { OverdraftWarning = resultingBalance < 0m, ResultingPocketBalance = resultingBalance });
    }

    // ─── Create & Edit Cost ────────────────────────────────────────────────────

    private static async Task<IResult> CreateCostAsync(
        [FromBody] CreateCostRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var errors = new List<(string Field, string Message)>();
        if (request.Amount <= 0m) errors.Add(("amount", "Cost amount must be greater than zero."));
        var txDate = request.TransactionDate ?? DateTimeOffset.UtcNow;
        if (txDate > DateTimeOffset.UtcNow.AddDays(1))
            errors.Add(("transactionDate", "Transaction date cannot be in the future."));
        if (errors.Count > 0) return Validation(errors);

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var (_, decimalPlaces) = await TransactionLedgerService.GetShopCurrencyAsync(context, shopId, cancellationToken);
        var closedError = await TransactionLedgerService.CheckMonthClosedErrorAsync(context, shopId, txDate, cancellationToken);
        if (closedError is not null) return Results.BadRequest(closedError);

        var pocket = await context.FinancialPockets
            .FirstOrDefaultAsync(p => p.Id == request.PocketId && p.ShopId == shopId && p.IsActive, cancellationToken);
        if (pocket is null) return Validation(("pocketId", "Selected account was not found or is archived."));

        var category = await context.CostCategories
            .FirstOrDefaultAsync(c => c.Id == request.CostCategoryId && c.ShopId == shopId && c.IsActive, cancellationToken);
        if (category is null) return Validation(("costCategoryId", "Selected cost category was not found or is archived."));

        if (request.AssetId.HasValue)
        {
            var assetExists = await context.Assets
                .AnyAsync(a => a.Id == request.AssetId.Value && a.ShopId == shopId, cancellationToken);
            if (!assetExists) return Validation(("assetId", "Selected asset was not found."));
        }

        if (request.ServiceTicketId.HasValue)
        {
            var ticketExists = await context.ServiceTickets
                .AsNoTracking()
                .AnyAsync(t => t.Id == request.ServiceTicketId.Value && t.ShopId == shopId && t.DeletedAt == null, cancellationToken);
            if (!ticketExists) return Validation(("serviceTicketId", "Selected service ticket was not found."));
        }

        TaxRate? taxRate = null;
        if (request.TaxRateId is > 0)
        {
            taxRate = await context.TaxRates
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == request.TaxRateId.Value && t.ShopId == shopId && t.IsActive, cancellationToken);
            if (taxRate is null)
                return Validation(("taxRateId", "Selected tax rate was not found or is inactive."));
        }

        var calcMode = string.Equals(request.TaxCalculationMode?.Trim(), nameof(TaxCalculationMode.Inclusive), StringComparison.OrdinalIgnoreCase)
            ? TaxCalculationMode.Inclusive
            : TaxCalculationMode.Exclusive;

        var actorUserId = GetUserId(principal);
        var rawAmount = FinancialLedgerCalculator.RoundMoney(request.Amount, decimalPlaces);
        var ratePercent = taxRate?.RatePercent ?? 0m;
        var taxResult = TaxCalculator.CalculateDocumentTax([new TaxLineInput(rawAmount, false)], 0m, ratePercent, calcMode, decimalPlaces);

        var txNumber = await TransactionLedgerService.GenerateTransactionNumberAsync(context, shopId, txDate, cancellationToken: cancellationToken);

        var tx = new FinancialTransaction
        {
            ShopId = shopId,
            TransactionNumber = txNumber,
            Type = FinancialTransactionType.Cost,
            Direction = FinancialDirection.Out,
            PocketId = pocket.Id,
            CostCategoryId = category.Id,
            AssetId = request.AssetId,
            ServiceTicketId = request.ServiceTicketId,
            SubtotalAmount = taxResult.SubtotalAmount,
            DiscountAmount = 0m,
            ShippingAmount = 0m,
            TaxRateId = taxRate?.Id,
            TaxRateNameSnapshot = taxRate?.Name,
            TaxRatePercent = ratePercent,
            TaxCalculationMode = calcMode,
            TaxAmount = taxResult.TaxAmount,
            NetAmount = taxResult.NetAmount,
            Amount = taxResult.GrossAmount,
            TransactionDate = txDate,
            CounterpartyName = TrimOrNull(request.CounterpartyName),
            ReferenceNumber = TrimOrNull(request.ReferenceNumber),
            Notes = TrimOrNull(request.Notes),
            CreatedByUserId = actorUserId
        };

        context.FinancialTransactions.Add(tx);
        await context.SaveChangesAsync(cancellationToken);

        var resultingBalance = await TransactionLedgerService.GetCurrentPocketBalanceAsync(context, shopId, pocket.Id, cancellationToken);

        await activityLogger.LogAsync(
            "FinancialTransaction",
            tx.Id,
            "CostRecorded",
            $"Recorded cost {tx.TransactionNumber} [{category.Name}] ({tx.Amount:0.##}) from {pocket.Name}",
            tx.Notes,
            cancellationToken: cancellationToken);

        var detail = await LoadTransactionDetailAsync(context, shopId, tx.Id, cancellationToken);
        return Results.Created(
            $"/api/v1/finance/{tx.Id}",
            detail! with { OverdraftWarning = resultingBalance < 0m, ResultingPocketBalance = resultingBalance });
    }

    private static async Task<IResult> UpdateCostMetadataAsync(
        int id,
        [FromBody] UpdateCostMetadataRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        CancellationToken cancellationToken)
    {
        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var tx = await context.FinancialTransactions
            .FirstOrDefaultAsync(t => t.Id == id && t.ShopId == shopId, cancellationToken);
        if (tx is null) return Results.NotFound();
        if (tx.Type != FinancialTransactionType.Cost)
            return Results.BadRequest("Metadata editing is only supported for Cost transactions.");
        if (tx.IsVoided)
            return Results.BadRequest("Voided transactions cannot be edited.");

        var closedError = await TransactionLedgerService.CheckMonthClosedErrorAsync(context, shopId, tx.TransactionDate, cancellationToken);
        if (closedError is not null) return Results.BadRequest(closedError);

        var category = await context.CostCategories
            .FirstOrDefaultAsync(c => c.Id == request.CostCategoryId && c.ShopId == shopId, cancellationToken);
        if (category is null) return Validation(("costCategoryId", "Selected cost category was not found."));

        if (request.AssetId.HasValue)
        {
            var assetExists = await context.Assets
                .AnyAsync(a => a.Id == request.AssetId.Value && a.ShopId == shopId, cancellationToken);
            if (!assetExists) return Validation(("assetId", "Selected asset was not found."));
        }

        if (request.ServiceTicketId.HasValue)
        {
            var ticketExists = await context.ServiceTickets
                .AsNoTracking()
                .AnyAsync(t => t.Id == request.ServiceTicketId.Value && t.ShopId == shopId && t.DeletedAt == null, cancellationToken);
            if (!ticketExists) return Validation(("serviceTicketId", "Selected service ticket was not found."));
        }

        tx.CostCategoryId = category.Id;
        tx.CounterpartyName = TrimOrNull(request.CounterpartyName);
        tx.ReferenceNumber = TrimOrNull(request.ReferenceNumber);
        tx.Notes = TrimOrNull(request.Notes);
        tx.AssetId = request.AssetId;
        tx.ServiceTicketId = request.ServiceTicketId;

        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "FinancialTransaction",
            tx.Id,
            "CostMetadataUpdated",
            $"Updated metadata for cost {tx.TransactionNumber}",
            cancellationToken: cancellationToken);

        return Results.Ok(await LoadTransactionDetailAsync(context, shopId, tx.Id, cancellationToken));
    }

    // ─── Create Transfer ───────────────────────────────────────────────────────

    private static async Task<IResult> CreateTransferAsync(
        [FromBody] CreateTransferRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var errors = new List<(string Field, string Message)>();
        if (request.FromPocketId == request.ToPocketId)
            errors.Add(("toPocketId", "Source and destination accounts must be different."));
        if (request.Amount <= 0m)
            errors.Add(("amount", "Transfer amount must be greater than zero."));
        if (request.TransferFee < 0m)
            errors.Add(("transferFee", "Transfer fee cannot be negative."));

        var txDate = request.TransactionDate ?? DateTimeOffset.UtcNow;
        if (txDate > DateTimeOffset.UtcNow.AddDays(1))
            errors.Add(("transactionDate", "Transaction date cannot be in the future."));
        if (errors.Count > 0) return Validation(errors);

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var (_, decimalPlaces) = await TransactionLedgerService.GetShopCurrencyAsync(context, shopId, cancellationToken);
        var closedError = await TransactionLedgerService.CheckMonthClosedErrorAsync(context, shopId, txDate, cancellationToken);
        if (closedError is not null) return Results.BadRequest(closedError);

        var fromPocket = await context.FinancialPockets
            .FirstOrDefaultAsync(p => p.Id == request.FromPocketId && p.ShopId == shopId && p.IsActive, cancellationToken);
        if (fromPocket is null) return Validation(("fromPocketId", "Source account was not found or is archived."));

        var toPocket = await context.FinancialPockets
            .FirstOrDefaultAsync(p => p.Id == request.ToPocketId && p.ShopId == shopId && p.IsActive, cancellationToken);
        if (toPocket is null) return Validation(("toPocketId", "Destination account was not found or is archived."));

        var actorUserId = GetUserId(principal);
        var amount = FinancialLedgerCalculator.RoundMoney(request.Amount, decimalPlaces);
        var fee = FinancialLedgerCalculator.RoundMoney(request.TransferFee, decimalPlaces);
        var groupKey = $"TRF-{Guid.NewGuid():N}"[..24].ToUpperInvariant();
        var refNumber = TrimOrNull(request.ReferenceNumber);
        var userNotes = TrimOrNull(request.Notes);

        await using var dbTx = await context.Database.BeginTransactionAsync(cancellationToken);

        var outNumber = await TransactionLedgerService.GenerateTransactionNumberAsync(context, shopId, txDate, sequenceOffset: 0, cancellationToken);
        var inNumber = await TransactionLedgerService.GenerateTransactionNumberAsync(context, shopId, txDate, sequenceOffset: 1, cancellationToken);

        var outTx = new FinancialTransaction
        {
            ShopId = shopId,
            TransactionNumber = outNumber,
            Type = FinancialTransactionType.TransferOut,
            Direction = FinancialDirection.Out,
            PocketId = fromPocket.Id,
            SubtotalAmount = amount,
            NetAmount = amount,
            Amount = amount,
            TransactionDate = txDate,
            ReferenceNumber = refNumber,
            CounterpartyName = $"To {toPocket.Name}",
            Notes = userNotes ?? $"Transfer to {toPocket.Name}",
            TransferGroupKey = groupKey,
            CreatedByUserId = actorUserId
        };

        var inTx = new FinancialTransaction
        {
            ShopId = shopId,
            TransactionNumber = inNumber,
            Type = FinancialTransactionType.TransferIn,
            Direction = FinancialDirection.In,
            PocketId = toPocket.Id,
            SubtotalAmount = amount,
            NetAmount = amount,
            Amount = amount,
            TransactionDate = txDate,
            ReferenceNumber = refNumber,
            CounterpartyName = $"From {fromPocket.Name}",
            Notes = userNotes ?? $"Transfer from {fromPocket.Name}",
            TransferGroupKey = groupKey,
            CreatedByUserId = actorUserId
        };

        context.FinancialTransactions.Add(outTx);
        context.FinancialTransactions.Add(inTx);

        FinancialTransaction? feeTx = null;
        if (fee > 0m)
        {
            var feeCategoryId = await context.CostCategories
                .AsNoTracking()
                .Where(c => c.ShopId == shopId && c.IsActive && (c.Code == TransactionLedgerService.DefaultBankAdminFeeCode || c.Name == "Bank & Gateway Fees"))
                .Select(c => (int?)c.Id)
                .FirstOrDefaultAsync(cancellationToken);

            var feeNumber = await TransactionLedgerService.GenerateTransactionNumberAsync(context, shopId, txDate, sequenceOffset: 2, cancellationToken);
            feeTx = new FinancialTransaction
            {
                ShopId = shopId,
                TransactionNumber = feeNumber,
                Type = FinancialTransactionType.Cost,
                Direction = FinancialDirection.Out,
                PocketId = fromPocket.Id,
                CostCategoryId = feeCategoryId,
                SubtotalAmount = fee,
                NetAmount = fee,
                Amount = fee,
                TransactionDate = txDate,
                ReferenceNumber = refNumber ?? outNumber,
                CounterpartyName = $"{fromPocket.Name} → {toPocket.Name}",
                Notes = $"Transfer / settlement fee ({fromPocket.Name} to {toPocket.Name})",
                TransferGroupKey = groupKey,
                CreatedByUserId = actorUserId
            };
            context.FinancialTransactions.Add(feeTx);
        }

        await context.SaveChangesAsync(cancellationToken);

        var resultingBalance = await TransactionLedgerService.GetCurrentPocketBalanceAsync(context, shopId, fromPocket.Id, cancellationToken);

        await activityLogger.LogAsync(
            "FinancialTransaction",
            outTx.Id,
            "PocketTransferRecorded",
            $"Transferred {amount:0.##} from {fromPocket.Name} to {toPocket.Name}" + (fee > 0m ? $" (fee: {fee:0.##})" : string.Empty),
            userNotes,
            cancellationToken: cancellationToken);

        await dbTx.CommitAsync(cancellationToken);

        var outDetail = (await LoadTransactionDetailAsync(context, shopId, outTx.Id, cancellationToken))!;
        var inDetail = (await LoadTransactionDetailAsync(context, shopId, inTx.Id, cancellationToken))!;
        var feeDetail = feeTx is null ? null : await LoadTransactionDetailAsync(context, shopId, feeTx.Id, cancellationToken);

        return Results.Created(
            $"/api/v1/finance/{outTx.Id}",
            new TransferResultDto(groupKey, outDetail, inDetail, feeDetail, resultingBalance < 0m, resultingBalance));
    }

    // ─── Owner Draw, Capital Injection & Reconciliation ────────────────────────

    private static Task<IResult> CreateOwnerDrawAsync(
        [FromBody] CreateOwnerDrawRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        return CreateEquityTransactionAsync(
            isDraw: true,
            pocketId: request.PocketId,
            amountRaw: request.Amount,
            distributionOwnerId: request.DistributionOwnerId,
            ownerName: request.OwnerName,
            transactionDate: request.TransactionDate,
            referenceNumber: request.ReferenceNumber,
            notes: request.Notes,
            context,
            shopContext,
            activityLogger,
            principal,
            cancellationToken);
    }

    private static Task<IResult> CreateCapitalInjectionAsync(
        [FromBody] CreateCapitalInjectionRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        return CreateEquityTransactionAsync(
            isDraw: false,
            pocketId: request.PocketId,
            amountRaw: request.Amount,
            distributionOwnerId: request.DistributionOwnerId,
            ownerName: request.OwnerName,
            transactionDate: request.TransactionDate,
            referenceNumber: request.ReferenceNumber,
            notes: request.Notes,
            context,
            shopContext,
            activityLogger,
            principal,
            cancellationToken);
    }

    private static async Task<IResult> CreateEquityTransactionAsync(
        bool isDraw,
        int pocketId,
        decimal amountRaw,
        int? distributionOwnerId,
        string? ownerName,
        DateTimeOffset? transactionDate,
        string? referenceNumber,
        string? notes,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var errors = new List<(string Field, string Message)>();
        if (amountRaw <= 0m) errors.Add(("amount", "Amount must be greater than zero."));
        var txDate = transactionDate ?? DateTimeOffset.UtcNow;
        if (txDate > DateTimeOffset.UtcNow.AddDays(1))
            errors.Add(("transactionDate", "Transaction date cannot be in the future."));
        if (errors.Count > 0) return Validation(errors);

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var (_, decimalPlaces) = await TransactionLedgerService.GetShopCurrencyAsync(context, shopId, cancellationToken);
        var closedError = await TransactionLedgerService.CheckMonthClosedErrorAsync(context, shopId, txDate, cancellationToken);
        if (closedError is not null) return Results.BadRequest(closedError);

        var pocket = await context.FinancialPockets
            .FirstOrDefaultAsync(p => p.Id == pocketId && p.ShopId == shopId && p.IsActive, cancellationToken);
        if (pocket is null) return Validation(("pocketId", "Selected account was not found or is archived."));

        string? ownerDisplay = null;
        if (distributionOwnerId.HasValue)
        {
            var owner = await context.ProfitDistributionOwners
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == distributionOwnerId.Value && o.ShopId == shopId, cancellationToken);
            if (owner is null)
                return Validation(("distributionOwnerId", "Selected distribution owner was not found."));
            ownerDisplay = owner.DisplayName;
        }

        var actorUserId = GetUserId(principal);
        var amount = FinancialLedgerCalculator.RoundMoney(amountRaw, decimalPlaces);
        var txNumber = await TransactionLedgerService.GenerateTransactionNumberAsync(context, shopId, txDate, cancellationToken: cancellationToken);
        var resolvedOwnerName = TrimOrNull(ownerName) ?? ownerDisplay ?? (isDraw ? "Owner" : "Capital Reinvestment");

        var tx = new FinancialTransaction
        {
            ShopId = shopId,
            TransactionNumber = txNumber,
            Type = isDraw ? FinancialTransactionType.OwnerDraw : FinancialTransactionType.CapitalInjection,
            Direction = isDraw ? FinancialDirection.Out : FinancialDirection.In,
            PocketId = pocket.Id,
            DistributionOwnerId = distributionOwnerId,
            SubtotalAmount = amount,
            NetAmount = amount,
            DiscountAmount = 0m,
            ShippingAmount = 0m,
            Amount = amount,
            TransactionDate = txDate,
            ReferenceNumber = TrimOrNull(referenceNumber),
            CounterpartyName = resolvedOwnerName,
            Notes = TrimOrNull(notes) ?? (isDraw ? $"Owner draw ({resolvedOwnerName})" : $"Capital injection ({resolvedOwnerName})"),
            CreatedByUserId = actorUserId
        };

        context.FinancialTransactions.Add(tx);
        await context.SaveChangesAsync(cancellationToken);

        var resultingBalance = await TransactionLedgerService.GetCurrentPocketBalanceAsync(context, shopId, pocket.Id, cancellationToken);

        await activityLogger.LogAsync(
            "FinancialTransaction",
            tx.Id,
            isDraw ? "OwnerDrawRecorded" : "CapitalInjectionRecorded",
            isDraw
                ? $"Recorded owner draw {tx.TransactionNumber} for {resolvedOwnerName} ({tx.Amount:0.##}) from {pocket.Name}"
                : $"Recorded capital injection {tx.TransactionNumber} from {resolvedOwnerName} ({tx.Amount:0.##}) into {pocket.Name}",
            tx.Notes,
            cancellationToken: cancellationToken);

        var detail = await LoadTransactionDetailAsync(context, shopId, tx.Id, cancellationToken);
        return Results.Created(
            $"/api/v1/finance/{tx.Id}",
            detail! with
            {
                OverdraftWarning = isDraw && resultingBalance < 0m,
                ResultingPocketBalance = resultingBalance
            });
    }

    private static async Task<IResult> ReconcileTransactionAsync(
        int id,
        [FromBody] ReconcileTransactionRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var extRef = TrimOrNull(request.ExternalReference);
        if (extRef is not null && extRef.Length > 120)
            return Validation(("externalReference", "External reference must be 120 characters or fewer."));

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var tx = await context.FinancialTransactions
            .FirstOrDefaultAsync(t => t.Id == id && t.ShopId == shopId, cancellationToken);
        if (tx is null) return Results.NotFound();

        var actorUserId = GetUserId(principal);
        tx.IsReconciled = request.IsReconciled;
        tx.ReconciledAt = request.IsReconciled ? DateTimeOffset.UtcNow : null;
        tx.ReconciledByUserId = request.IsReconciled ? actorUserId : null;
        if (request.ExternalReference is not null)
        {
            tx.ExternalReference = extRef;
        }

        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "FinancialTransaction",
            tx.Id,
            request.IsReconciled ? "FinancialTransactionReconciled" : "FinancialTransactionUnreconciled",
            $"{(request.IsReconciled ? "Marked" : "Unmarked")} {tx.TransactionNumber} as reconciled",
            tx.ExternalReference,
            cancellationToken: cancellationToken);

        return Results.Ok(await LoadTransactionDetailAsync(context, shopId, tx.Id, cancellationToken));
    }

    private static async Task<IResult> BatchReconcileTransactionsAsync(
        [FromBody] BatchReconcileRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        if (request.TransactionIds is null || request.TransactionIds.Count == 0)
            return Validation(("transactionIds", "At least one transaction id is required."));

        var extRef = TrimOrNull(request.ExternalReference);
        if (extRef is not null && extRef.Length > 120)
            return Validation(("externalReference", "External reference must be 120 characters or fewer."));

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var ids = request.TransactionIds.Distinct().ToList();
        var txs = await context.FinancialTransactions
            .Where(t => t.ShopId == shopId && ids.Contains(t.Id))
            .ToListAsync(cancellationToken);

        if (txs.Count == 0) return Results.Ok(new { updatedCount = 0 });

        var actorUserId = GetUserId(principal);
        var now = DateTimeOffset.UtcNow;
        foreach (var tx in txs)
        {
            tx.IsReconciled = request.IsReconciled;
            tx.ReconciledAt = request.IsReconciled ? now : null;
            tx.ReconciledByUserId = request.IsReconciled ? actorUserId : null;
            if (request.ExternalReference is not null)
            {
                tx.ExternalReference = extRef;
            }
        }

        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "FinancialTransaction",
            txs[0].Id,
            request.IsReconciled ? "FinancialTransactionsBatchReconciled" : "FinancialTransactionsBatchUnreconciled",
            $"{(request.IsReconciled ? "Marked" : "Unmarked")} {txs.Count} transactions as reconciled",
            cancellationToken: cancellationToken);

        return Results.Ok(new { updatedCount = txs.Count });
    }

    // ─── Void Transaction ──────────────────────────────────────────────────────

    private static async Task<IResult> VoidTransactionAsync(
        int id,
        [FromBody] VoidTransactionRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var reason = TrimOrNull(request.Reason);
        if (reason is null || reason.Length > 500)
            return Validation(("reason", "Void reason is required and must be 500 characters or fewer."));

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var tx = await context.FinancialTransactions
            .Include(t => t.Items)
            .FirstOrDefaultAsync(t => t.Id == id && t.ShopId == shopId, cancellationToken);
        if (tx is null) return Results.NotFound();
        if (tx.IsVoided) return Results.BadRequest("Transaction has already been voided.");

        var isTicketPayment = tx.Type is FinancialTransactionType.TicketSale or FinancialTransactionType.TicketRefund && tx.PaymentRecordId.HasValue;
        if (isTicketPayment && !request.ConfirmTicketSync)
        {
            return Results.BadRequest("Ticket-linked payments require confirmation to void because voiding also updates the linked Service Ticket's payment ledger.");
        }

        if (tx.DistributionRunId.HasValue)
        {
            return Results.BadRequest("Transactions created by a monthly profit distribution must be voided from the distribution run.");
        }

        var closedError = await TransactionLedgerService.CheckMonthClosedErrorAsync(context, shopId, tx.TransactionDate, cancellationToken);
        if (closedError is not null) return Results.BadRequest(closedError);

        var actorUserId = GetUserId(principal);
        var now = DateTimeOffset.UtcNow;

        await using var dbTx = await context.Database.BeginTransactionAsync(cancellationToken);

        if (isTicketPayment)
        {
            var record = await context.PaymentRecords
                .FirstOrDefaultAsync(r => r.Id == tx.PaymentRecordId!.Value && r.ShopId == shopId, cancellationToken);
            if (record is not null && !record.IsVoided)
            {
                var ticket = await context.ServiceTickets
                    .Include(item => item.Status)
                    .Include(item => item.Customer)
                    .FirstOrDefaultAsync(item => item.Id == record.ServiceTicketId && item.ShopId == shopId, cancellationToken);

                if (ticket is not null && ticket.DeletedAt == null)
                {
                    var before = await TicketBillingService.GetBillingSnapshotAsync(context, shopId, ticket, cancellationToken);
                    var deltaOnVoid = record.EntryType == PaymentEntryType.Payment ? -record.TransactionAmount : record.TransactionAmount;
                    if (TicketBillingCalculator.RoundMoney(before.AmountPaid + deltaOnVoid) < 0m)
                    {
                        return Results.BadRequest("Cannot void this payment because subsequent refunds depend on its balance.");
                    }
                }

                record.IsVoided = true;
                record.VoidedAt = now;
                record.VoidedByUserId = actorUserId;
                record.VoidReason = reason;

                tx.IsVoided = true;
                tx.VoidedAt = now;
                tx.VoidedByUserId = actorUserId;
                tx.VoidReason = reason;
                await context.SaveChangesAsync(cancellationToken);

                if (ticket is not null)
                {
                    var after = await TicketBillingService.RecalculateTicketBillingAsync(
                        context,
                        shopId,
                        ticket,
                        actorUserId,
                        forceFormulaWhenZero: false,
                        logStatusTransitionHistory: false,
                        cancellationToken: cancellationToken);
                    context.ServiceTicketHistories.Add(new ServiceTicketHistory
                    {
                        ShopId = shopId,
                        ServiceTicketId = ticket.Id,
                        EventType = TicketHistoryEventType.PaymentUpdated,
                        ActorUserId = actorUserId,
                        Reason = reason,
                        Note = $"Voided {record.EntryType} ({tx.TransactionNumber}) of {record.TransactionAmount.ToString("0.##", CultureInfo.InvariantCulture)} from Finance Ledger: status {after.PaymentStatus}, paid {after.AmountPaid.ToString("0.##", CultureInfo.InvariantCulture)}",
                        IsPublicVisible = false
                    });
                }
            }
            else
            {
                tx.IsVoided = true;
                tx.VoidedAt = now;
                tx.VoidedByUserId = actorUserId;
                tx.VoidReason = reason;
            }
        }
        else
        {
            var voidError = await TransactionLedgerService.VoidNonTicketPaymentTransactionCoreAsync(
                context, shopId, tx, actorUserId, reason, now, cancellationToken);
            if (voidError is not null) return Results.BadRequest(voidError);
        }

        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "FinancialTransaction",
            tx.Id,
            "FinancialTransactionVoided",
            $"Voided transaction {tx.TransactionNumber} ({tx.Type}, {tx.Amount:0.##})",
            reason,
            cancellationToken: cancellationToken);

        await dbTx.CommitAsync(cancellationToken);

        return Results.Ok(await LoadTransactionDetailAsync(context, shopId, tx.Id, cancellationToken));
    }

    // ─── Quick Inventory Creation ──────────────────────────────────────────────

    private static async Task<IResult> QuickCreateInventoryItemAsync(
        [FromBody] QuickInventoryRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        CancellationToken cancellationToken)
    {
        var name = TrimOrNull(request.Name);
        var sku = TrimOrNull(request.Sku)?.ToUpperInvariant();
        if (name is null) return Validation(("name", "Item name is required."));
        if (sku is null) return Validation(("sku", "SKU is required."));

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var (_, decimalPlaces) = await TransactionLedgerService.GetShopCurrencyAsync(context, shopId, cancellationToken);
        var duplicate = await context.InventoryItems
            .AnyAsync(i => i.ShopId == shopId && i.Sku == sku, cancellationToken);
        if (duplicate)
            return Validation(("sku", $"An inventory item with SKU '{sku}' already exists."));

        var costPrice = FinancialLedgerCalculator.RoundMoney(Math.Max(0m, request.CostPrice), decimalPlaces);
        var resolvedSalePrice = request.SalePrice is > 0m
            ? FinancialLedgerCalculator.RoundMoney(request.SalePrice.Value, decimalPlaces)
            : costPrice;

        var item = new InventoryItem
        {
            ShopId = shopId,
            CategoryId = request.CategoryId is > 0 ? request.CategoryId : null,
            Sku = sku,
            Name = name,
            Unit = TrimOrNull(request.Unit) ?? "pcs",
            ItemType = InventoryItemType.SparePart,
            Condition = InventoryCondition.New,
            CostPrice = costPrice,
            PurchasePrice = costPrice,
            SalePrice = resolvedSalePrice,
            FixedSalePrice = resolvedSalePrice,
            TaxPercent = 0m,
            SupplierName = TrimOrNull(request.SupplierName),
            IsActive = true
        };

        context.InventoryItems.Add(item);
        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "InventoryItem",
            item.Id,
            "InventoryItemQuickCreated",
            $"Quick-created inventory item '{item.Name}' ({item.Sku})",
            cancellationToken: cancellationToken);

        return Results.Created($"/api/v1/inventory/items/{item.Id}", new
        {
            item.Id,
            item.Sku,
            item.Name,
            item.Unit,
            item.CostPrice,
            item.SalePrice,
            item.FixedSalePrice,
            item.OnHandQuantity,
            item.ReservedQuantity,
            item.IsActive
        });
    }

    // ─── Monthly Report, Period Closing & Setup Templates ──────────────────────

    private static async Task<IResult> GetMonthlyReportAsync(
        int? year,
        int? month,
        AppDbContext context,
        IShopContext shopContext,
        PayrollCalculationService payrollService,
        CancellationToken cancellationToken)
    {
        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var shopTz = await TransactionLedgerService.GetShopTimeZoneAsync(context, shopId, cancellationToken);
        var nowLocal = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, shopTz);
        var resolvedYear = year ?? nowLocal.Year;
        var resolvedMonth = month ?? nowLocal.Month;

        if (resolvedYear < 2000 || resolvedYear > 2100 || resolvedMonth < 1 || resolvedMonth > 12)
            return Results.BadRequest("Invalid year or month.");

        var report = await TransactionLedgerService.BuildMonthlyReportAsync(
            context,
            payrollService,
            shopId,
            resolvedYear,
            resolvedMonth,
            cancellationToken);

        return Results.Ok(report);
    }

    private static async Task<IResult> ExportMonthlyReportAsync(
        int? year,
        int? month,
        string? format,
        string? locale,
        AppDbContext context,
        IShopContext shopContext,
        PayrollCalculationService payrollService,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var shopTz = await TransactionLedgerService.GetShopTimeZoneAsync(context, shopId, cancellationToken);
        var nowLocal = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, shopTz);
        var resolvedYear = year ?? nowLocal.Year;
        var resolvedMonth = month ?? nowLocal.Month;

        if (resolvedYear < 2000 || resolvedYear > 2100 || resolvedMonth < 1 || resolvedMonth > 12)
            return Results.BadRequest("Invalid year or month.");

        var report = await TransactionLedgerService.BuildMonthlyReportAsync(
            context,
            payrollService,
            shopId,
            resolvedYear,
            resolvedMonth,
            cancellationToken);

        var dist = await ProfitDistributionService.BuildMonthlyDistributionAsync(
            context, payrollService, shopId, resolvedYear, resolvedMonth, report, cancellationToken);

        var shopProfile = await GetShopProfileSettings.ReadSettingsAsync(context, shopContext, cancellationToken);
        var userId = GetUserId(principal);
        var user = await context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        var preparedByName = TransactionLedgerService.FormatUserName(user);
        var effectiveLocale = string.Equals(locale, "id", StringComparison.OrdinalIgnoreCase) ? "id" : "en";
        var safeMonth = new string(report.MonthLabel.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_').ToArray());
        if (string.IsNullOrWhiteSpace(safeMonth)) safeMonth = $"{resolvedYear}-{resolvedMonth:00}";

        if (string.Equals(format, "xlsx", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(format, "excel", StringComparison.OrdinalIgnoreCase))
        {
            var xlsxBytes = MonthlyReportExportBuilder.BuildXlsx(
                report,
                dist,
                shopProfile,
                preparedByName,
                nowLocal,
                effectiveLocale);
            return Results.File(
                xlsxBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"monthly-financial-report-{safeMonth}.xlsx");
        }

        var csvBytes = MonthlyReportExportBuilder.BuildCsv(
            report,
            dist,
            shopProfile,
            preparedByName,
            nowLocal,
            effectiveLocale);
        return Results.File(csvBytes, "text/csv; charset=utf-8", $"monthly-financial-report-{safeMonth}.csv");
    }

    private static async Task<IResult> CloseMonthAsync(
        int year,
        int month,
        [FromBody] CloseMonthRequest? request,
        AppDbContext context,
        IShopContext shopContext,
        PayrollCalculationService payrollService,
        IActivityLogger activityLogger,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        if (year < 2000 || year > 2100 || month < 1 || month > 12)
            return Results.BadRequest("Invalid year or month.");

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var existing = await context.FinancialMonthClosures
            .FirstOrDefaultAsync(c => c.ShopId == shopId && c.Year == year && c.Month == month, cancellationToken);

        if (existing is not null && existing.Status == MonthClosureStatus.Closed)
            return Results.BadRequest($"Month {year:D4}-{month:D2} is already closed.");

        var report = await TransactionLedgerService.BuildMonthlyReportAsync(
            context,
            payrollService,
            shopId,
            year,
            month,
            cancellationToken);

        if (!report.TransfersBalanced || !report.LedgerBalanced)
            return Results.BadRequest("Cannot close month because account balances or transfers are out of balance.");

        var actorUserId = GetUserId(principal);
        var snapshotJson = JsonSerializer.Serialize(new
        {
            report.PocketRows,
            report.Pnl,
            report.CostsByCategory,
            report.TaxSummary
        });

        if (existing is null)
        {
            existing = new FinancialMonthClosure
            {
                ShopId = shopId,
                Year = year,
                Month = month,
                Status = MonthClosureStatus.Closed,
                OpeningTotalBalance = report.OpeningTotalBalance,
                TotalInflows = report.TotalInflows,
                TotalOutflows = report.TotalOutflows,
                ClosingTotalBalance = report.ClosingTotalBalance,
                SnapshotJson = snapshotJson,
                Notes = TrimOrNull(request?.Notes),
                ClosedByUserId = actorUserId,
                ClosedAt = DateTimeOffset.UtcNow
            };
            context.FinancialMonthClosures.Add(existing);
        }
        else
        {
            existing.Status = MonthClosureStatus.Closed;
            existing.OpeningTotalBalance = report.OpeningTotalBalance;
            existing.TotalInflows = report.TotalInflows;
            existing.TotalOutflows = report.TotalOutflows;
            existing.ClosingTotalBalance = report.ClosingTotalBalance;
            existing.SnapshotJson = snapshotJson;
            existing.Notes = TrimOrNull(request?.Notes);
            existing.ClosedByUserId = actorUserId;
            existing.ClosedAt = DateTimeOffset.UtcNow;
            existing.ReopenedByUserId = null;
            existing.ReopenedAt = null;
            existing.ReopenReason = null;
        }

        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "FinancialMonthClosure",
            existing.Id,
            "FinancialMonthClosed",
            $"Closed financial month {year:D4}-{month:D2} (Closing Balance: {report.ClosingTotalBalance:0.##})",
            existing.Notes,
            cancellationToken: cancellationToken);

        var refreshed = await TransactionLedgerService.BuildMonthlyReportAsync(
            context,
            payrollService,
            shopId,
            year,
            month,
            cancellationToken);
        return Results.Ok(refreshed);
    }

    private static async Task<IResult> ReopenMonthAsync(
        int year,
        int month,
        [FromBody] ReopenMonthRequest request,
        AppDbContext context,
        IShopContext shopContext,
        PayrollCalculationService payrollService,
        IActivityLogger activityLogger,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var reason = TrimOrNull(request.Reason);
        if (reason is null || reason.Length > 500)
            return Validation(("reason", "A reason is required to reopen a closed month."));

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var closure = await context.FinancialMonthClosures
            .FirstOrDefaultAsync(c => c.ShopId == shopId && c.Year == year && c.Month == month, cancellationToken);

        if (closure is null || closure.Status != MonthClosureStatus.Closed)
            return Results.BadRequest($"Month {year:D4}-{month:D2} is not currently closed.");

        closure.Status = MonthClosureStatus.Reopened;
        closure.ReopenedByUserId = GetUserId(principal);
        closure.ReopenedAt = DateTimeOffset.UtcNow;
        closure.ReopenReason = reason;

        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "FinancialMonthClosure",
            closure.Id,
            "FinancialMonthReopened",
            $"Reopened financial month {year:D4}-{month:D2}",
            reason,
            cancellationToken: cancellationToken);

        var refreshed = await TransactionLedgerService.BuildMonthlyReportAsync(
            context,
            payrollService,
            shopId,
            year,
            month,
            cancellationToken);
        return Results.Ok(refreshed);
    }

    private static async Task<IResult> ApplySetupTemplateEndpointAsync(
        [FromBody] ApplySetupTemplateRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.TemplateKey))
            return Validation(("templateKey", "Template key is required."));

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var workspace = await context.Shops.FirstOrDefaultAsync(s => s.Id == shopId, cancellationToken);
        if (workspace is null) return Results.NotFound();

        try
        {
            var featureConfig = await FinanceProvisioningHelper.ApplySetupTemplateAsync(
                context, workspace, request.TemplateKey, cancellationToken);

            await activityLogger.LogAsync(
                "Workspace",
                workspace.Id,
                "FinanceSetupTemplateApplied",
                $"Applied finance setup template '{request.TemplateKey}'",
                cancellationToken: cancellationToken);

            return Results.Ok(new { templateKey = request.TemplateKey, featureConfig });
        }
        catch (ArgumentException ex)
        {
            return Validation(("templateKey", ex.Message));
        }
    }

    private static async Task<IResult> UpdateFinanceFeatureConfigAsync(
        [FromBody] UpdateFinanceFeatureConfigRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        CancellationToken cancellationToken)
    {
        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var workspace = await context.Shops.FirstOrDefaultAsync(s => s.Id == shopId, cancellationToken);
        if (workspace is null) return Results.NotFound();

        var existing = IndustryBlueprintCatalog.DeserializeFeatureConfig(
            workspace.FeatureConfig,
            workspace.IndustryBlueprintKey,
            workspace.OperatingMode);

        var updated = existing with
        {
            EnableFinance = request.EnableFinance,
            EnableStandaloneSales = request.EnableStandaloneSales,
            EnableOperationalFloats = request.EnableOperationalFloats,
            EnableExternalReconciliation = request.EnableExternalReconciliation,
            EnableMonthEndClose = request.EnableMonthEndClose,
            EnableProfitDistribution = request.EnableProfitDistribution
        };

        workspace.FeatureConfig = IndustryBlueprintCatalog.SerializeFeatureConfig(updated);
        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "Workspace",
            workspace.Id,
            "FinanceFeatureConfigUpdated",
            "Updated finance module feature toggles",
            cancellationToken: cancellationToken);

        return Results.Ok(updated);
    }

    // ─── Helpers ───────────────────────────────────────────────────────────────

    private static async Task<TransactionDetailDto?> LoadTransactionDetailAsync(
        AppDbContext context,
        int shopId,
        int id,
        CancellationToken cancellationToken)
    {
        var tx = await context.FinancialTransactions
            .AsNoTracking()
            .Include(t => t.Pocket)
            .Include(t => t.ServiceTicket)
            .Include(t => t.Customer)
            .Include(t => t.CostCategory)
            .Include(t => t.Asset)
            .Include(t => t.CreatedByUser)
            .Include(t => t.VoidedByUser)
            .Include(t => t.ReconciledByUser)
            .Include(t => t.Items)
                .ThenInclude(i => i.InventoryItem)
            .FirstOrDefaultAsync(t => t.Id == id && t.ShopId == shopId, cancellationToken);

        if (tx is null) return null;

        var items = tx.Items
            .OrderBy(i => i.Id)
            .Select(i => new TransactionItemDto(
                i.Id,
                i.InventoryItemId,
                i.InventoryItem?.Sku,
                i.Description,
                i.Quantity,
                i.UnitPrice,
                i.LineTotal,
                i.CostPriceSnapshot,
                i.IsTaxExempt,
                i.TaxAmount))
            .ToList();

        return new TransactionDetailDto(
            tx.Id,
            tx.TransactionNumber,
            tx.Type.ToString(),
            tx.Direction.ToString(),
            tx.PocketId,
            tx.Pocket.Name,
            tx.Pocket.PocketType.ToString(),
            tx.SubtotalAmount,
            tx.DiscountAmount,
            tx.ShippingAmount,
            tx.Amount,
            tx.TransactionDate,
            tx.ReferenceNumber,
            tx.CounterpartyName,
            tx.Notes,
            tx.ServiceTicketId,
            tx.ServiceTicket?.TicketNumber,
            tx.PaymentRecordId,
            tx.CustomerId,
            tx.Customer?.FullName,
            tx.CostCategoryId,
            tx.CostCategory?.Name,
            tx.AssetId,
            tx.Asset?.AssetTag,
            tx.Asset?.Name,
            tx.PayrollPayoutId,
            tx.TransferGroupKey,
            TransactionLedgerService.FormatUserName(tx.CreatedByUser),
            tx.CreatedAt,
            tx.IsVoided,
            tx.VoidedAt,
            tx.VoidedByUser is null ? null : TransactionLedgerService.FormatUserName(tx.VoidedByUser),
            tx.VoidReason,
            items,
            OverdraftWarning: false,
            ResultingPocketBalance: null,
            IsReconciled: tx.IsReconciled,
            ReconciledAt: tx.ReconciledAt,
            ReconciledByName: tx.ReconciledByUser is null ? null : TransactionLedgerService.FormatUserName(tx.ReconciledByUser),
            ExternalReference: tx.ExternalReference,
            DistributionRunId: tx.DistributionRunId,
            DistributionOwnerId: tx.DistributionOwnerId,
            CustomerPhone: tx.Customer?.PhoneNumber,
            TaxRateId: tx.TaxRateId,
            TaxRateNameSnapshot: tx.TaxRateNameSnapshot,
            TaxRatePercent: tx.TaxRatePercent,
            TaxCalculationMode: tx.TaxCalculationMode.ToString(),
            TaxAmount: tx.TaxAmount,
            NetAmount: tx.NetAmount == 0m && tx.TaxAmount == 0m ? tx.Amount : tx.NetAmount,
            ServiceTicketIsDeleted: tx.ServiceTicket != null && tx.ServiceTicket.DeletedAt != null);
    }

    private static int GetUserId(ClaimsPrincipal principal)
    {
        var raw = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub");
        return int.TryParse(raw, out var id) ? id : 1;
    }

    private static async Task<bool> HasAnyPermissionAsync(
        AppDbContext context,
        ClaimsPrincipal principal,
        int shopId,
        IReadOnlyCollection<string> permissionCodes,
        CancellationToken cancellationToken)
    {
        var raw = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub");
        if (!int.TryParse(raw, out var userId)) return false;

        return await context.ShopUsers
            .AsNoTracking()
            .Where(su => su.ShopId == shopId && su.UserId == userId && su.Status == ShopUserStatus.Active)
            .SelectMany(su => su.Roles)
            .SelectMany(sur => sur.Role.RolePermissions)
            .AnyAsync(rp => permissionCodes.Contains(rp.Permission.Code), cancellationToken);
    }

    private static string? TrimOrNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool TryParseDefined<TEnum>(string? value, out TEnum parsed) where TEnum : struct, Enum
        => Enum.TryParse(value, ignoreCase: true, out parsed) && Enum.IsDefined(parsed);

    private static IResult Validation(params (string Field, string Message)[] errors)
        => Validation((IEnumerable<(string Field, string Message)>)errors);

    private static IResult Validation(IEnumerable<(string Field, string Message)> errors)
    {
        var dict = errors
            .GroupBy(e => e.Field)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Message).ToArray());
        return Results.ValidationProblem(dict);
    }
}
