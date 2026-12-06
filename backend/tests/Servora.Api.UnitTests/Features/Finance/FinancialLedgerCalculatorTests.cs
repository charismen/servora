using FluentAssertions;
using Servora.Api.Features.Finance;
using Servora.Api.Features.Inventory;

namespace Servora.Api.UnitTests.Features.Finance;

public class FinancialLedgerCalculatorTests
{
    [Fact]
    public void RoundMoney_ShouldUseAwayFromZeroAndRespectDecimals()
    {
        FinancialLedgerCalculator.RoundMoney(10.5m, 0).Should().Be(11m);
        FinancialLedgerCalculator.RoundMoney(10.125m, 2).Should().Be(10.13m);
        FinancialLedgerCalculator.RoundMoney(10.1235m, 3).Should().Be(10.124m);
    }

    [Fact]
    public void ComputeWeightedAverageCost_ShouldCalculateProperly()
    {
        // 10 units @ 100 + 10 units @ 200 = 20 units @ 150
        FinancialLedgerCalculator.ComputeWeightedAverageCost(10m, 100m, 10m, 200m, 2).Should().Be(150m);
        // Existing 0 qty -> new cost
        FinancialLedgerCalculator.ComputeWeightedAverageCost(0m, 99m, 5m, 40m, 2).Should().Be(40m);
        // Zero added -> keeps clamped existing cost
        FinancialLedgerCalculator.ComputeWeightedAverageCost(5m, 50m, 0m, 100m, 2).Should().Be(50m);
    }

    [Fact]
    public void ComputeBalanceDelta_EstimateSettlementFee_And_FloatStatus_ShouldComputeAccurately()
    {
        FinancialLedgerCalculator.ComputeBalanceDelta(FinancialDirection.In, 250.555m, 2).Should().Be(250.56m);
        FinancialLedgerCalculator.ComputeBalanceDelta(FinancialDirection.Out, 250.555m, 2).Should().Be(-250.56m);

        // 2.9% of 1000 + 5 = 29 + 5 = 34
        FinancialLedgerCalculator.EstimateSettlementFee(1000m, 2.9m, 5m, 2).Should().Be(34m);
        FinancialLedgerCalculator.EstimateSettlementFee(0m, 2.9m, 5m, 2).Should().Be(0m);

        var (deficit, surplus) = FinancialLedgerCalculator.ComputeFloatStatus(true, 1000m, 400m, 2);
        deficit.Should().Be(600m);
        surplus.Should().Be(0m);

        var (deficit2, surplus2) = FinancialLedgerCalculator.ComputeFloatStatus(true, 1000m, 1250m, 2);
        deficit2.Should().Be(0m);
        surplus2.Should().Be(250m);

        var (dNull, sNull) = FinancialLedgerCalculator.ComputeFloatStatus(false, 1000m, 400m, 2);
        dNull.Should().BeNull();
        sNull.Should().BeNull();
    }

    [Fact]
    public void ComputePhysicalAccountGroups_ShouldGroupActivePocketsCaseInsensitively()
    {
        var pockets = new[]
        {
            new PocketBalanceDto(1, "Operating Cash", "Cash", true, 100m, 50m, 20m, 130m, false, null, 2, true, null, 3, "Main Vault"),
            new PocketBalanceDto(2, "Float Reserve", "Cash", false, 200m, 0m, 50m, 150m, false, null, 1, true, null, 1, "main vault"),
            new PocketBalanceDto(3, "Unlinked", "Bank", true, 500m, 0m, 0m, 500m, false, null, 3, true, null, 0, null)
        };

        var groups = FinancialLedgerCalculator.ComputePhysicalAccountGroups(pockets, 2);

        groups.Should().HaveCount(1);
        groups[0].PocketCount.Should().Be(2);
        groups[0].OpeningBalance.Should().Be(300m);
        groups[0].TotalInflows.Should().Be(50m);
        groups[0].TotalOutflows.Should().Be(70m);
        groups[0].TotalBalance.Should().Be(280m);
        groups[0].PocketIds.Should().Equal(2, 1);
    }

    [Fact]
    public void ComputeTicketPartsCogs_ShouldSubtractReturnsFromConsumptions()
    {
        var movements = new (InventoryMovementType, decimal, decimal?, decimal)[]
        {
            (InventoryMovementType.Consume, 3m, 50m, 40m), // 150
            (InventoryMovementType.Return, 1m, null, 50m)   // -50
        };

        FinancialLedgerCalculator.ComputeTicketPartsCogs(movements, 2).Should().Be(100m);
    }

    [Fact]
    public void ComputePocketMonthlyRow_And_AggregateTotals_ShouldBalanceOpeningInflowsOutflowsAndClosing()
    {
        var prior = new[]
        {
            new LedgerTxSlice(1, FinancialTransactionType.TicketSale, FinancialDirection.In, 200m, DateTimeOffset.UtcNow.AddMonths(-1), null, null)
        };
        var month = new[]
        {
            new LedgerTxSlice(1, FinancialTransactionType.StandaloneSale, FinancialDirection.In, 500m, DateTimeOffset.UtcNow, null, null),
            new LedgerTxSlice(1, FinancialTransactionType.TransferOut, FinancialDirection.Out, 150m, DateTimeOffset.UtcNow, null, null),
            new LedgerTxSlice(1, FinancialTransactionType.Cost, FinancialDirection.Out, 50m, DateTimeOffset.UtcNow, 1, "Rent")
        };

        var row1 = FinancialLedgerCalculator.ComputePocketMonthlyRow(1, "Cash", "Cash", true, 1000m, prior, month, 2);
        var row2 = FinancialLedgerCalculator.ComputePocketMonthlyRow(
            2,
            "Bank",
            "Bank",
            true,
            0m,
            [],
            [new LedgerTxSlice(2, FinancialTransactionType.TransferIn, FinancialDirection.In, 150m, DateTimeOffset.UtcNow, null, null)],
            2);

        row1.OpeningBalance.Should().Be(1200m);
        row1.TotalInflows.Should().Be(500m);
        row1.TotalOutflows.Should().Be(200m);
        row1.ClosingBalance.Should().Be(1500m);
        row1.IsBalanced.Should().BeTrue();

        var totals = FinancialLedgerCalculator.AggregateTotals([row1, row2], 2);
        totals.OpeningTotal.Should().Be(1200m);
        totals.TotalInflows.Should().Be(650m);
        totals.TotalOutflows.Should().Be(200m);
        totals.ClosingTotal.Should().Be(1650m);
        totals.TransfersIn.Should().Be(150m);
        totals.TransfersOut.Should().Be(150m);
        totals.TransfersBalanced.Should().BeTrue();
        totals.LedgerBalanced.Should().BeTrue();
    }
}
