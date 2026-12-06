using FluentAssertions;
using Servora.Api.Features.Finance;

namespace Servora.Api.UnitTests.Features.Finance;

public class ProfitDistributionCalculatorTests
{
    private static DistributionRuleInput MakeRule(
        int id,
        string name,
        DistributionRuleType ruleType,
        DistributionActionType actionType,
        decimal? percentage = null,
        decimal? fixedAmount = null,
        DistributionHeadcountSource headcountSource = DistributionHeadcountSource.ActiveShopUsers,
        int? manualHeadcount = null,
        DistributionRoundingMode roundingMode = DistributionRoundingMode.None,
        decimal roundingUnit = 0m,
        int sortOrder = 1,
        int? targetPocketId = 2) =>
        new(id, name, null, ruleType, actionType, percentage, fixedAmount, headcountSource, manualHeadcount, 1, targetPocketId, 10, roundingMode, roundingUnit, sortOrder);

    private static DistributionOwnerInput MakeOwner(
        int id,
        string name,
        decimal sharePercent,
        DistributionRoundingMode roundingMode = DistributionRoundingMode.RoundDown,
        decimal roundingUnit = 1000m,
        int sortOrder = 1) =>
        new(id, name, null, sharePercent, 1, roundingMode, roundingUnit, sortOrder);

    [Fact]
    public void Calculate_FullWaterfall_ShouldComputeRulesFloatPayrollOwnersAndRemainders()
    {
        var input = new DistributionCalculationInput(
            DistributableBase: 100_000m,
            PayrollPaid: 10_000m,
            PayrollPending: 5_000m,
            IncludePendingPayroll: true,
            PayrollAlreadyDeductedInBase: false,
            Rules:
            [
                MakeRule(1, "Tax Reserve 10%", DistributionRuleType.PercentageOfBase, DistributionActionType.TransferToPocket, percentage: 10m, sortOrder: 1),
                MakeRule(2, "Ops Fee", DistributionRuleType.FixedAmount, DistributionActionType.AllocationExpense, fixedAmount: 5_000m, sortOrder: 2),
                MakeRule(3, "Team Bonus", DistributionRuleType.PerHeadcount, DistributionActionType.AllocationExpense, fixedAmount: 1_000m, headcountSource: DistributionHeadcountSource.ManualCount, manualHeadcount: 3, sortOrder: 3),
                MakeRule(4, "Cash Drawer Top-up", DistributionRuleType.OperationalFloatReplenishment, DistributionActionType.TransferToPocket, sortOrder: 4, targetPocketId: 5)
            ],
            Owners:
            [
                MakeOwner(1, "Partner A", 60m, DistributionRoundingMode.RoundDown, 1000m, 1),
                MakeOwner(2, "Partner B", 40m, DistributionRoundingMode.RoundDown, 1000m, 2)
            ],
            FloatPockets:
            [
                new DistributionFloatPocketInput(5, "Petty Cash", CurrentBalance: 3_000m, TargetFloatBalance: 10_000m)
            ],
            ActiveShopUsersCount: 5,
            ActiveNonOwnerStaffCount: 3,
            DefaultSourcePocketId: 1,
            RemainderTargetPocketId: 2,
            DecimalPlaces: 0);

        var result = ProfitDistributionCalculator.Calculate(input);

        // AllocationExpense rules: 5,000 + 3,000 = 8,000; Savings Transfer: 10,000; Float Replenishment: 7,000
        result.TotalAllocations.Should().Be(8_000m);
        result.TotalSavingsTransfers.Should().Be(10_000m);
        result.TotalFloatReplenishment.Should().Be(7_000m);
        // Payroll deduction = 10,000 + 5,000 = 15,000
        result.PayrollDeductionTotal.Should().Be(15_000m);
        // Owner pool = 100,000 - 25,000 - 15,000 = 60,000
        result.OwnerPoolAmount.Should().Be(60_000m);
        // Owner A = 36,000, Owner B = 24,000 -> total 60,000, remainder 0
        result.TotalOwnerDraws.Should().Be(60_000m);
        result.RoundingRemainderAmount.Should().Be(0m);
    }

    [Fact]
    public void Calculate_PayrollAlreadyDeductedInAccrualBase_ShouldNotDeductPayrollAgain()
    {
        var input = new DistributionCalculationInput(
            DistributableBase: 50_000m,
            PayrollPaid: 12_000m,
            PayrollPending: 3_000m,
            IncludePendingPayroll: true,
            PayrollAlreadyDeductedInBase: true,
            Rules: [],
            Owners: [MakeOwner(1, "Solo Owner", 100m, DistributionRoundingMode.None, 0m)],
            FloatPockets: [],
            ActiveShopUsersCount: 2,
            ActiveNonOwnerStaffCount: 1,
            DefaultSourcePocketId: 1,
            RemainderTargetPocketId: 2,
            DecimalPlaces: 2);

        var result = ProfitDistributionCalculator.Calculate(input);

        result.PayrollDeductionTotal.Should().Be(0m);
        result.OwnerPoolAmount.Should().Be(50_000m);
        result.TotalOwnerDraws.Should().Be(50_000m);
    }

    [Fact]
    public void Calculate_OwnerShareRoundingAndCapitalReinvestment_ShouldComputeExactSweep()
    {
        // Owners take 50% + 30% = 80% of 100.00 -> 20.00 capital reinvestment.
        // Plus Floor(33.33, 1) -> 33 + Floor(20.00, 1) -> etc.
        // When RemainderTargetPocketId is null, remaining pool becomes CapitalReinvestment.
        var inputWithoutSweepTarget = new DistributionCalculationInput(
            DistributableBase: 100.00m,
            PayrollPaid: 0m,
            PayrollPending: 0m,
            IncludePendingPayroll: false,
            PayrollAlreadyDeductedInBase: false,
            Rules: [],
            Owners:
            [
                MakeOwner(1, "Partner A", 50m, DistributionRoundingMode.RoundDown, 10m, 1),
                MakeOwner(2, "Partner B", 33m, DistributionRoundingMode.RoundDown, 10m, 2)
            ],
            FloatPockets: [],
            ActiveShopUsersCount: 2,
            ActiveNonOwnerStaffCount: 0,
            DefaultSourcePocketId: 1,
            RemainderTargetPocketId: null,
            DecimalPlaces: 2);

        var capResult = ProfitDistributionCalculator.Calculate(inputWithoutSweepTarget);
        capResult.TotalOwnerDraws.Should().Be(80m);
        capResult.RoundingRemainderAmount.Should().Be(20m);
        capResult.CapitalReinvestmentAmount.Should().Be(20m);
        capResult.TotalSavingsTransfers.Should().Be(0m);

        // When RemainderTargetPocketId is set, remaining pool is swept into RemainderSweep transfer.
        var sweepResult = ProfitDistributionCalculator.Calculate(inputWithoutSweepTarget with { RemainderTargetPocketId = 2 });
        sweepResult.TotalOwnerDraws.Should().Be(80m);
        sweepResult.RoundingRemainderAmount.Should().Be(20m);
        sweepResult.TotalSavingsTransfers.Should().Be(20m);
        sweepResult.CapitalReinvestmentAmount.Should().Be(0m);
    }

    [Fact]
    public void Calculate_OverridesAndSkips_ShouldAdjustFinalAmounts()
    {
        var rule = MakeRule(7, "Reserve", DistributionRuleType.PercentageOfBase, DistributionActionType.TransferToPocket, percentage: 10m);
        var owner = MakeOwner(9, "Founder", 100m, DistributionRoundingMode.None, 0m);

        var overrides = new Dictionary<string, DistributionLineOverride>
        {
            [ProfitDistributionCalculator.BuildRuleOverrideKey(7)] = new(FinalAmount: 2_500m, IsSkipped: false),
            [ProfitDistributionCalculator.BuildOwnerOverrideKey(9)] = new(FinalAmount: null, IsSkipped: true)
        };

        var input = new DistributionCalculationInput(
            DistributableBase: 20_000m,
            PayrollPaid: 0m,
            PayrollPending: 0m,
            IncludePendingPayroll: false,
            PayrollAlreadyDeductedInBase: false,
            Rules: [rule],
            Owners: [owner],
            FloatPockets: [],
            ActiveShopUsersCount: 1,
            ActiveNonOwnerStaffCount: 0,
            DefaultSourcePocketId: 1,
            RemainderTargetPocketId: 2,
            OverridesByKey: overrides,
            DecimalPlaces: 0);

        var result = ProfitDistributionCalculator.Calculate(input);

        var ruleLine = result.Lines.Single(l => l.Key == ProfitDistributionCalculator.BuildRuleOverrideKey(7));
        ruleLine.ComputedAmount.Should().Be(2_000m);
        ruleLine.FinalAmount.Should().Be(2_500m);
        ruleLine.IsOverridden.Should().BeTrue();

        var ownerLine = result.Lines.Single(l => l.Key == ProfitDistributionCalculator.BuildOwnerOverrideKey(9));
        ownerLine.IsSkipped.Should().BeTrue();
        ownerLine.FinalAmount.Should().Be(0m);
        result.TotalOwnerDraws.Should().Be(0m);
        result.TotalSavingsTransfers.Should().Be(20_000m); // 2,500 rule + 17,500 remainder sweep
        result.UnallocatedFinalBalance.Should().Be(0m);
    }

    [Theory]
    [InlineData(1234.56, DistributionRoundingMode.RoundDown, 10, 2, 1230)]
    [InlineData(1234.56, DistributionRoundingMode.RoundUp, 10, 2, 1240)]
    [InlineData(1234.56, DistributionRoundingMode.RoundNearest, 10, 2, 1230)]
    [InlineData(1236.56, DistributionRoundingMode.RoundNearest, 10, 2, 1240)]
    [InlineData(12.349, DistributionRoundingMode.RoundDown, 0.1, 3, 12.3)]
    public void ApplyRounding_ShouldRespectModeUnitAndDecimals(
        decimal amount,
        DistributionRoundingMode mode,
        decimal unit,
        int decimalPlaces,
        decimal expected)
    {
        ProfitDistributionCalculator.ApplyRounding(amount, mode, unit, decimalPlaces).Should().Be(expected);
    }
}
