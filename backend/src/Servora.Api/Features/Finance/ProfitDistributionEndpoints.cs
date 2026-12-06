using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Servora.Api.Features.Identity.Permissions;
using Servora.Api.Features.Identity.Users;
using Servora.Api.Features.Payroll;
using Servora.Api.Features.Shops;
using Servora.Api.Infrastructure.Activity;
using Servora.Api.Infrastructure.Data;
using Servora.Api.Infrastructure.ShopContext;

namespace Servora.Api.Features.Finance;

public static class ProfitDistributionEndpoints
{
    public sealed record UpdateDistributionConfigRequest(
        string? BaseMode,
        int? DefaultSourcePocketId,
        int? RemainderTargetPocketId,
        string DefaultOwnerRoundingMode,
        decimal DefaultOwnerRoundingUnit,
        bool IncludePendingPayroll,
        bool WarnCashExceedsAccrual);

    public sealed record CreateDistributionRuleRequest(
        string Name,
        string? Code,
        string RuleType,
        string ActionType,
        decimal? Percentage,
        decimal? FixedAmount,
        string HeadcountSource,
        int? ManualHeadcount,
        int? DefaultSourcePocketId,
        int? TargetPocketId,
        int? CostCategoryId,
        string RoundingMode,
        decimal RoundingUnit,
        int SortOrder,
        bool IsActive = true);

    public sealed record UpdateDistributionRuleRequest(
        string Name,
        string? Code,
        string RuleType,
        string ActionType,
        decimal? Percentage,
        decimal? FixedAmount,
        string HeadcountSource,
        int? ManualHeadcount,
        int? DefaultSourcePocketId,
        int? TargetPocketId,
        int? CostCategoryId,
        string RoundingMode,
        decimal RoundingUnit,
        int SortOrder,
        bool IsActive);

    public sealed record CreateDistributionOwnerRequest(
        string DisplayName,
        int? ShopUserId,
        decimal SharePercent,
        int? DefaultSourcePocketId,
        string RoundingMode,
        decimal RoundingUnit,
        int SortOrder,
        bool IsActive = true);

    public sealed record UpdateDistributionOwnerRequest(
        string DisplayName,
        int? ShopUserId,
        decimal SharePercent,
        int? DefaultSourcePocketId,
        string RoundingMode,
        decimal RoundingUnit,
        int SortOrder,
        bool IsActive);

    public sealed record VoidDistributionRunRequest(string Reason);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/finance/distribution/config", GetConfigAsync)
            .WithName("GetProfitDistributionConfig")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsRead);

        app.MapPut("/finance/distribution/config", UpdateConfigAsync)
            .WithName("UpdateProfitDistributionConfig")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsManage);

        app.MapGet("/finance/distribution/rules", ListRulesAsync)
            .WithName("ListProfitDistributionRules")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsRead);

        app.MapPost("/finance/distribution/rules", CreateRuleAsync)
            .WithName("CreateProfitDistributionRule")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsManage);

        app.MapPut("/finance/distribution/rules/{id:int}", UpdateRuleAsync)
            .WithName("UpdateProfitDistributionRule")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsManage);

        app.MapDelete("/finance/distribution/rules/{id:int}", DeleteRuleAsync)
            .WithName("DeleteProfitDistributionRule")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsManage);

        app.MapGet("/finance/distribution/owners", ListOwnersAsync)
            .WithName("ListProfitDistributionOwners")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsRead);

        app.MapPost("/finance/distribution/owners", CreateOwnerAsync)
            .WithName("CreateProfitDistributionOwner")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsManage);

        app.MapPut("/finance/distribution/owners/{id:int}", UpdateOwnerAsync)
            .WithName("UpdateProfitDistributionOwner")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsManage);

        app.MapDelete("/finance/distribution/owners/{id:int}", DeleteOwnerAsync)
            .WithName("DeleteProfitDistributionOwner")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsManage);

        app.MapGet("/finance/distribution/{year:int}/{month:int}", GetMonthlyDistributionAsync)
            .WithName("GetMonthlyProfitDistribution")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsRead);

        app.MapPut("/finance/distribution/{year:int}/{month:int}/draft", SaveMonthlyDraftAsync)
            .WithName("SaveMonthlyProfitDistributionDraft")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsManage);

        app.MapPost("/finance/distribution/{year:int}/{month:int}/execute", ExecuteMonthlyDistributionAsync)
            .WithName("ExecuteMonthlyProfitDistribution")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsManage);

        app.MapPost("/finance/distribution/runs/{runId:int}/void", VoidDistributionRunAsync)
            .WithName("VoidProfitDistributionRun")
            .WithOpenApi()
            .RequireAuthorization(ApplicationPermissions.TransactionsManage);
    }

    private static async Task<IResult> GetConfigAsync(
        AppDbContext context,
        IShopContext shopContext,
        CancellationToken cancellationToken)
    {
        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var config = await ProfitDistributionService.GetOrInitializeConfigAsync(context, shopId, cancellationToken);
        return Results.Ok(new DistributionConfigDto(
            config.Id,
            config.BaseMode.ToString(),
            config.DefaultSourcePocketId,
            config.DefaultSourcePocket?.Name,
            config.RemainderTargetPocketId,
            config.RemainderTargetPocket?.Name,
            config.DefaultOwnerRoundingMode.ToString(),
            config.DefaultOwnerRoundingUnit,
            config.IncludePendingPayroll,
            config.WarnCashExceedsAccrual));
    }

    private static async Task<IResult> UpdateConfigAsync(
        [FromBody] UpdateDistributionConfigRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        CancellationToken cancellationToken)
    {
        var baseMode = DistributionBaseMode.CashBasis;
        if (!string.IsNullOrWhiteSpace(request.BaseMode) &&
            !Enum.TryParse(request.BaseMode.Trim(), ignoreCase: true, out baseMode))
        {
            return Validation(("baseMode", "Invalid distribution base mode."));
        }

        if (!Enum.TryParse<DistributionRoundingMode>(request.DefaultOwnerRoundingMode, ignoreCase: true, out var roundingMode))
            return Validation(("defaultOwnerRoundingMode", "Invalid rounding mode."));

        if (request.DefaultOwnerRoundingUnit < 0m)
            return Validation(("defaultOwnerRoundingUnit", "Rounding unit cannot be negative."));

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);

        if (request.DefaultSourcePocketId.HasValue &&
            !await context.FinancialPockets.AnyAsync(p => p.ShopId == shopId && p.Id == request.DefaultSourcePocketId.Value && p.ArchivedAt == null, cancellationToken))
        {
            return Validation(("defaultSourcePocketId", "Default source account not found."));
        }

        if (request.RemainderTargetPocketId.HasValue &&
            !await context.FinancialPockets.AnyAsync(p => p.ShopId == shopId && p.Id == request.RemainderTargetPocketId.Value && p.ArchivedAt == null, cancellationToken))
        {
            return Validation(("remainderTargetPocketId", "Remainder target account not found."));
        }

        var config = await ProfitDistributionService.GetOrInitializeConfigAsync(context, shopId, cancellationToken);
        config.BaseMode = baseMode;
        config.DefaultSourcePocketId = request.DefaultSourcePocketId;
        config.RemainderTargetPocketId = request.RemainderTargetPocketId;
        config.DefaultOwnerRoundingMode = roundingMode;
        config.DefaultOwnerRoundingUnit = request.DefaultOwnerRoundingUnit;
        config.IncludePendingPayroll = request.IncludePendingPayroll;
        config.WarnCashExceedsAccrual = request.WarnCashExceedsAccrual;

        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "ProfitDistributionConfig",
            config.Id,
            "ProfitDistributionConfigUpdated",
            $"Updated profit distribution config (BaseMode: {config.BaseMode})",
            cancellationToken: cancellationToken);

        var refreshed = await ProfitDistributionService.GetOrInitializeConfigAsync(context, shopId, cancellationToken);
        return Results.Ok(new DistributionConfigDto(
            refreshed.Id,
            refreshed.BaseMode.ToString(),
            refreshed.DefaultSourcePocketId,
            refreshed.DefaultSourcePocket?.Name,
            refreshed.RemainderTargetPocketId,
            refreshed.RemainderTargetPocket?.Name,
            refreshed.DefaultOwnerRoundingMode.ToString(),
            refreshed.DefaultOwnerRoundingUnit,
            refreshed.IncludePendingPayroll,
            refreshed.WarnCashExceedsAccrual));
    }

    private static async Task<IResult> ListRulesAsync(
        AppDbContext context,
        IShopContext shopContext,
        CancellationToken cancellationToken)
    {
        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var rules = await context.ProfitDistributionRules
            .AsNoTracking()
            .Include(r => r.DefaultSourcePocket)
            .Include(r => r.TargetPocket)
            .Include(r => r.CostCategory)
            .Where(r => r.ShopId == shopId)
            .OrderBy(r => r.SortOrder)
            .ThenBy(r => r.Id)
            .Select(r => new DistributionRuleDto(
                r.Id,
                r.Name,
                r.Code,
                r.RuleType.ToString(),
                r.ActionType.ToString(),
                r.Percentage,
                r.FixedAmount,
                r.HeadcountSource.ToString(),
                r.ManualHeadcount,
                r.DefaultSourcePocketId,
                r.DefaultSourcePocket != null ? r.DefaultSourcePocket.Name : null,
                r.TargetPocketId,
                r.TargetPocket != null ? r.TargetPocket.Name : null,
                r.CostCategoryId,
                r.CostCategory != null ? r.CostCategory.Name : null,
                r.RoundingMode.ToString(),
                r.RoundingUnit,
                r.SortOrder,
                r.IsActive))
            .ToListAsync(cancellationToken);

        return Results.Ok(rules);
    }

    private static async Task<IResult> CreateRuleAsync(
        [FromBody] CreateDistributionRuleRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        CancellationToken cancellationToken)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name) || name.Length > 120)
            return Validation(("name", "Rule name is required (max 120 characters)."));

        if (!Enum.TryParse<DistributionRuleType>(request.RuleType, ignoreCase: true, out var ruleType))
            return Validation(("ruleType", "Invalid rule type."));

        if (!Enum.TryParse<DistributionActionType>(request.ActionType, ignoreCase: true, out var actionType))
            return Validation(("actionType", "Invalid action type."));

        var headcountSource = DistributionHeadcountSource.ActiveShopUsers;
        if (!string.IsNullOrWhiteSpace(request.HeadcountSource) &&
            !Enum.TryParse(request.HeadcountSource, ignoreCase: true, out headcountSource))
        {
            return Validation(("headcountSource", "Invalid headcount source."));
        }

        var roundingMode = DistributionRoundingMode.None;
        if (!string.IsNullOrWhiteSpace(request.RoundingMode) &&
            !Enum.TryParse(request.RoundingMode, ignoreCase: true, out roundingMode))
        {
            return Validation(("roundingMode", "Invalid rounding mode."));
        }

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        if (await context.ProfitDistributionRules.AnyAsync(r => r.ShopId == shopId && r.Name == name, cancellationToken))
            return Validation(("name", $"A distribution rule named '{name}' already exists."));

        var validationErr = await ValidateRuleTargetsAsync(context, shopId, actionType, request.DefaultSourcePocketId, request.TargetPocketId, request.CostCategoryId, cancellationToken);
        if (validationErr is not null)
            return validationErr;

        var rule = new ProfitDistributionRule
        {
            ShopId = shopId,
            Name = name,
            Code = string.IsNullOrWhiteSpace(request.Code) ? null : request.Code.Trim(),
            RuleType = ruleType,
            ActionType = actionType,
            Percentage = request.Percentage,
            FixedAmount = request.FixedAmount,
            HeadcountSource = headcountSource,
            ManualHeadcount = request.ManualHeadcount,
            DefaultSourcePocketId = request.DefaultSourcePocketId,
            TargetPocketId = actionType == DistributionActionType.TransferToPocket ? request.TargetPocketId : null,
            CostCategoryId = actionType == DistributionActionType.AllocationExpense ? request.CostCategoryId : null,
            RoundingMode = roundingMode,
            RoundingUnit = request.RoundingUnit > 0m ? request.RoundingUnit : 1m,
            SortOrder = request.SortOrder,
            IsActive = request.IsActive
        };

        context.ProfitDistributionRules.Add(rule);
        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "ProfitDistributionRule",
            rule.Id,
            "ProfitDistributionRuleCreated",
            $"Created distribution rule '{rule.Name}' ({rule.RuleType})",
            cancellationToken: cancellationToken);

        return Results.Created($"/api/v1/finance/distribution/rules/{rule.Id}", new { rule.Id });
    }

    private static async Task<IResult> UpdateRuleAsync(
        int id,
        [FromBody] UpdateDistributionRuleRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        CancellationToken cancellationToken)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name) || name.Length > 120)
            return Validation(("name", "Rule name is required (max 120 characters)."));

        if (!Enum.TryParse<DistributionRuleType>(request.RuleType, ignoreCase: true, out var ruleType))
            return Validation(("ruleType", "Invalid rule type."));

        if (!Enum.TryParse<DistributionActionType>(request.ActionType, ignoreCase: true, out var actionType))
            return Validation(("actionType", "Invalid action type."));

        if (!Enum.TryParse<DistributionHeadcountSource>(request.HeadcountSource, ignoreCase: true, out var headcountSource))
            return Validation(("headcountSource", "Invalid headcount source."));

        if (!Enum.TryParse<DistributionRoundingMode>(request.RoundingMode, ignoreCase: true, out var roundingMode))
            return Validation(("roundingMode", "Invalid rounding mode."));

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var rule = await context.ProfitDistributionRules.FirstOrDefaultAsync(r => r.ShopId == shopId && r.Id == id, cancellationToken);
        if (rule is null)
            return Results.NotFound();

        if (await context.ProfitDistributionRules.AnyAsync(r => r.ShopId == shopId && r.Name == name && r.Id != id, cancellationToken))
            return Validation(("name", $"A distribution rule named '{name}' already exists."));

        var validationErr = await ValidateRuleTargetsAsync(context, shopId, actionType, request.DefaultSourcePocketId, request.TargetPocketId, request.CostCategoryId, cancellationToken);
        if (validationErr is not null)
            return validationErr;

        rule.Name = name;
        rule.Code = string.IsNullOrWhiteSpace(request.Code) ? null : request.Code.Trim();
        rule.RuleType = ruleType;
        rule.ActionType = actionType;
        rule.Percentage = request.Percentage;
        rule.FixedAmount = request.FixedAmount;
        rule.HeadcountSource = headcountSource;
        rule.ManualHeadcount = request.ManualHeadcount;
        rule.DefaultSourcePocketId = request.DefaultSourcePocketId;
        rule.TargetPocketId = actionType == DistributionActionType.TransferToPocket ? request.TargetPocketId : null;
        rule.CostCategoryId = actionType == DistributionActionType.AllocationExpense ? request.CostCategoryId : null;
        rule.RoundingMode = roundingMode;
        rule.RoundingUnit = request.RoundingUnit > 0m ? request.RoundingUnit : 1m;
        rule.SortOrder = request.SortOrder;
        rule.IsActive = request.IsActive;

        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "ProfitDistributionRule",
            rule.Id,
            "ProfitDistributionRuleUpdated",
            $"Updated distribution rule '{rule.Name}'",
            cancellationToken: cancellationToken);

        return Results.Ok(new { rule.Id });
    }

    private static async Task<IResult> DeleteRuleAsync(
        int id,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        CancellationToken cancellationToken)
    {
        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var rule = await context.ProfitDistributionRules.FirstOrDefaultAsync(r => r.ShopId == shopId && r.Id == id, cancellationToken);
        if (rule is null)
            return Results.NotFound();

        var isReferenced = await context.FinancialDistributionRunLines
            .AnyAsync(l => l.ShopId == shopId && l.SourceRuleId == id, cancellationToken);

        if (isReferenced)
        {
            rule.IsActive = false;
            await context.SaveChangesAsync(cancellationToken);
            return Results.Ok(new { rule.Id, archived = true });
        }

        context.ProfitDistributionRules.Remove(rule);
        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "ProfitDistributionRule",
            id,
            "ProfitDistributionRuleDeleted",
            $"Deleted distribution rule '{rule.Name}'",
            cancellationToken: cancellationToken);

        return Results.NoContent();
    }

    private static async Task<IResult> ListOwnersAsync(
        AppDbContext context,
        IShopContext shopContext,
        CancellationToken cancellationToken)
    {
        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var owners = await context.ProfitDistributionOwners
            .AsNoTracking()
            .Include(o => o.ShopUser).ThenInclude(su => su!.User)
            .Include(o => o.DefaultSourcePocket)
            .Where(o => o.ShopId == shopId)
            .OrderBy(o => o.SortOrder)
            .ThenBy(o => o.Id)
            .ToListAsync(cancellationToken);

        return Results.Ok(owners.Select(o => new DistributionOwnerDto(
            o.Id,
            o.DisplayName,
            o.ShopUserId,
            o.ShopUser?.User is null ? null : TransactionLedgerService.FormatUserName(o.ShopUser.User),
            o.SharePercent,
            o.DefaultSourcePocketId,
            o.DefaultSourcePocket?.Name,
            o.RoundingMode.ToString(),
            o.RoundingUnit,
            o.SortOrder,
            o.IsActive)));
    }

    private static async Task<IResult> CreateOwnerAsync(
        [FromBody] CreateDistributionOwnerRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        CancellationToken cancellationToken)
    {
        var name = request.DisplayName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name) || name.Length > 120)
            return Validation(("displayName", "Owner display name is required."));

        if (request.SharePercent < 0m || request.SharePercent > 100m)
            return Validation(("sharePercent", "Share percentage must be between 0 and 100."));

        var roundingMode = DistributionRoundingMode.RoundDown;
        if (!string.IsNullOrWhiteSpace(request.RoundingMode) &&
            !Enum.TryParse(request.RoundingMode, ignoreCase: true, out roundingMode))
        {
            return Validation(("roundingMode", "Invalid rounding mode."));
        }

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        if (request.ShopUserId.HasValue &&
            !await context.ShopUsers.AnyAsync(su => su.ShopId == shopId && su.Id == request.ShopUserId.Value && su.Status == ShopUserStatus.Active, cancellationToken))
        {
            return Validation(("shopUserId", "Selected staff member was not found in this workspace."));
        }

        if (request.DefaultSourcePocketId.HasValue &&
            !await context.FinancialPockets.AnyAsync(p => p.ShopId == shopId && p.Id == request.DefaultSourcePocketId.Value && p.ArchivedAt == null, cancellationToken))
        {
            return Validation(("defaultSourcePocketId", "Default source account not found."));
        }

        var owner = new ProfitDistributionOwner
        {
            ShopId = shopId,
            DisplayName = name,
            ShopUserId = request.ShopUserId,
            SharePercent = request.SharePercent,
            DefaultSourcePocketId = request.DefaultSourcePocketId,
            RoundingMode = roundingMode,
            RoundingUnit = request.RoundingUnit >= 0m ? request.RoundingUnit : 1000m,
            SortOrder = request.SortOrder,
            IsActive = request.IsActive
        };

        context.ProfitDistributionOwners.Add(owner);
        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "ProfitDistributionOwner",
            owner.Id,
            "ProfitDistributionOwnerCreated",
            $"Added profit distribution owner '{owner.DisplayName}' ({owner.SharePercent:0.##}%)",
            cancellationToken: cancellationToken);

        return Results.Created($"/api/v1/finance/distribution/owners/{owner.Id}", new { owner.Id });
    }

    private static async Task<IResult> UpdateOwnerAsync(
        int id,
        [FromBody] UpdateDistributionOwnerRequest request,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        CancellationToken cancellationToken)
    {
        var name = request.DisplayName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name) || name.Length > 120)
            return Validation(("displayName", "Owner display name is required."));

        if (request.SharePercent < 0m || request.SharePercent > 100m)
            return Validation(("sharePercent", "Share percentage must be between 0 and 100."));

        if (!Enum.TryParse<DistributionRoundingMode>(request.RoundingMode, ignoreCase: true, out var roundingMode))
            return Validation(("roundingMode", "Invalid rounding mode."));

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var owner = await context.ProfitDistributionOwners.FirstOrDefaultAsync(o => o.ShopId == shopId && o.Id == id, cancellationToken);
        if (owner is null)
            return Results.NotFound();

        if (request.ShopUserId.HasValue &&
            !await context.ShopUsers.AnyAsync(su => su.ShopId == shopId && su.Id == request.ShopUserId.Value && su.Status == ShopUserStatus.Active, cancellationToken))
        {
            return Validation(("shopUserId", "Selected staff member was not found in this workspace."));
        }

        if (request.DefaultSourcePocketId.HasValue &&
            !await context.FinancialPockets.AnyAsync(p => p.ShopId == shopId && p.Id == request.DefaultSourcePocketId.Value && p.ArchivedAt == null, cancellationToken))
        {
            return Validation(("defaultSourcePocketId", "Default source account not found."));
        }

        owner.DisplayName = name;
        owner.ShopUserId = request.ShopUserId;
        owner.SharePercent = request.SharePercent;
        owner.DefaultSourcePocketId = request.DefaultSourcePocketId;
        owner.RoundingMode = roundingMode;
        owner.RoundingUnit = request.RoundingUnit >= 0m ? request.RoundingUnit : owner.RoundingUnit;
        owner.SortOrder = request.SortOrder;
        owner.IsActive = request.IsActive;

        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "ProfitDistributionOwner",
            owner.Id,
            "ProfitDistributionOwnerUpdated",
            $"Updated profit distribution owner '{owner.DisplayName}' ({owner.SharePercent:0.##}%)",
            cancellationToken: cancellationToken);

        return Results.Ok(new { owner.Id });
    }

    private static async Task<IResult> DeleteOwnerAsync(
        int id,
        AppDbContext context,
        IShopContext shopContext,
        IActivityLogger activityLogger,
        CancellationToken cancellationToken)
    {
        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var owner = await context.ProfitDistributionOwners.FirstOrDefaultAsync(o => o.ShopId == shopId && o.Id == id, cancellationToken);
        if (owner is null)
            return Results.NotFound();

        var isReferenced = await context.FinancialDistributionRunLines
            .AnyAsync(l => l.ShopId == shopId && l.OwnerId == id, cancellationToken)
            || await context.FinancialTransactions
                .AnyAsync(t => t.ShopId == shopId && t.DistributionOwnerId == id, cancellationToken);

        if (isReferenced)
        {
            owner.IsActive = false;
            await context.SaveChangesAsync(cancellationToken);
            return Results.Ok(new { owner.Id, archived = true });
        }

        context.ProfitDistributionOwners.Remove(owner);
        await context.SaveChangesAsync(cancellationToken);

        await activityLogger.LogAsync(
            "ProfitDistributionOwner",
            id,
            "ProfitDistributionOwnerDeleted",
            $"Deleted profit distribution owner '{owner.DisplayName}'",
            cancellationToken: cancellationToken);

        return Results.NoContent();
    }

    private static async Task<IResult> GetMonthlyDistributionAsync(
        int year,
        int month,
        AppDbContext context,
        IShopContext shopContext,
        PayrollCalculationService payrollService,
        CancellationToken cancellationToken)
    {
        if (year < 2000 || year > 2100 || month < 1 || month > 12)
            return Results.BadRequest("Invalid year or month.");

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var dto = await ProfitDistributionService.BuildMonthlyDistributionAsync(
            context, payrollService, shopId, year, month, null, cancellationToken);
        return Results.Ok(dto);
    }

    private static async Task<IResult> SaveMonthlyDraftAsync(
        int year,
        int month,
        [FromBody] SaveDistributionDraftRequest request,
        AppDbContext context,
        IShopContext shopContext,
        PayrollCalculationService payrollService,
        IActivityLogger activityLogger,
        CancellationToken cancellationToken)
    {
        if (year < 2000 || year > 2100 || month < 1 || month > 12)
            return Results.BadRequest("Invalid year or month.");

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        try
        {
            var dto = await ProfitDistributionService.SaveDraftAsync(
                context, payrollService, activityLogger, shopId, year, month, request, cancellationToken);
            return Results.Ok(dto);
        }
        catch (InvalidOperationException ex)
        {
            return Results.BadRequest(new { message = ex.Message });
        }
    }

    private static async Task<IResult> ExecuteMonthlyDistributionAsync(
        int year,
        int month,
        [FromBody] ExecuteDistributionRequest request,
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
        var userId = GetUserId(principal);
        if (!userId.HasValue)
            return Results.Unauthorized();

        try
        {
            var dto = await ProfitDistributionService.ExecuteRunAsync(
                context, payrollService, activityLogger, shopId, year, month, userId.Value, request, cancellationToken);
            return Results.Ok(dto);
        }
        catch (InvalidOperationException ex)
        {
            return Results.BadRequest(new { message = ex.Message });
        }
    }

    private static async Task<IResult> VoidDistributionRunAsync(
        int runId,
        [FromBody] VoidDistributionRunRequest request,
        AppDbContext context,
        IShopContext shopContext,
        PayrollCalculationService payrollService,
        IActivityLogger activityLogger,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var reason = request.Reason?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(reason))
            return Validation(("reason", "A reason is required to void a distribution run."));

        var shopId = await shopContext.GetCurrentShopIdAsync(cancellationToken);
        var userId = GetUserId(principal);
        if (!userId.HasValue)
            return Results.Unauthorized();

        try
        {
            var dto = await ProfitDistributionService.VoidRunAsync(
                context, payrollService, activityLogger, shopId, runId, userId.Value, reason, cancellationToken);
            return Results.Ok(dto);
        }
        catch (KeyNotFoundException)
        {
            return Results.NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Results.BadRequest(new { message = ex.Message });
        }
    }

    private static async Task<IResult?> ValidateRuleTargetsAsync(
        AppDbContext context,
        int shopId,
        DistributionActionType actionType,
        int? defaultSourcePocketId,
        int? targetPocketId,
        int? costCategoryId,
        CancellationToken cancellationToken)
    {
        if (defaultSourcePocketId.HasValue &&
            !await context.FinancialPockets.AnyAsync(p => p.ShopId == shopId && p.Id == defaultSourcePocketId.Value && p.ArchivedAt == null, cancellationToken))
        {
            return Validation(("defaultSourcePocketId", "Default source account not found."));
        }

        if (actionType == DistributionActionType.TransferToPocket)
        {
            if (targetPocketId.HasValue &&
                !await context.FinancialPockets.AnyAsync(p => p.ShopId == shopId && p.Id == targetPocketId.Value && p.ArchivedAt == null, cancellationToken))
            {
                return Validation(("targetPocketId", "Target account not found."));
            }
        }
        else if (actionType == DistributionActionType.AllocationExpense)
        {
            if (costCategoryId.HasValue &&
                !await context.CostCategories.AnyAsync(c => c.ShopId == shopId && c.Id == costCategoryId.Value, cancellationToken))
            {
                return Validation(("costCategoryId", "Cost category not found."));
            }
        }

        return null;
    }

    private static int? GetUserId(ClaimsPrincipal principal)
    {
        var raw = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub");
        return int.TryParse(raw, out var id) ? id : null;
    }

    private static IResult Validation(params (string Key, string Message)[] errors)
    {
        var dict = errors
            .GroupBy(e => e.Key)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Message).ToArray());
        return Results.ValidationProblem(dict);
    }
}
