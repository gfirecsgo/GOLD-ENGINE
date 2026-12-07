using GoldEngine.Core;
using GoldEngine.Risk;
using static GoldEngine.Tests.TestData;

namespace GoldEngine.Tests;

public sealed class PositionSizerTests
{
    [Theory]
    [InlineData(0, 99, 25, 0)]     // entry zero
    [InlineData(-1, 99, 25, 0)]    // entry negative
    [InlineData(100, 0, 25, 0)]    // stop zero
    [InlineData(100, 99, 0, 0)]    // risk zero
    [InlineData(100, 99, -1, 0)]   // risk negative
    [InlineData(100, 99, 25, -1)]  // negative costs
    public void InvalidInputIsRejected(decimal entry, decimal stop, decimal risk, decimal costs)
    {
        var result = PositionSizer.Calculate(Spec(), entry, stop, risk, costs);

        Assert.False(result.CanTrade);
        Assert.Equal(0m, result.Volume);
        Assert.Equal("INVALID_INPUT", result.ReasonCode);
    }

    public static TheoryData<InstrumentSpecification> InvalidSpecs() => new()
    {
        Spec(contractSize: 0m),
        Spec(tickSize: 0m),
        Spec(tickValue: 0m),
        Spec(minimumVolume: 0m),
        Spec(volumeStep: 0m),
        new InstrumentSpecification(" ", 100m, 0.01m, 1m, 0.01m, 0.01m),
    };

    [Theory]
    [MemberData(nameof(InvalidSpecs))]
    public void InvalidSpecificationIsRejected(InstrumentSpecification spec)
    {
        var result = PositionSizer.Calculate(spec, 100m, 99m, 25m);
        Assert.Equal("INVALID_INPUT", result.ReasonCode);
    }

    [Fact]
    public void ZeroStopDistanceWithoutCostsIsRejected()
    {
        var result = PositionSizer.Calculate(Spec(), 100m, 100m, 25m);

        Assert.False(result.CanTrade);
        Assert.Equal("INVALID_LOSS_MODEL", result.ReasonCode);
    }

    [Fact]
    public void ExactBudgetGivesExactVolume()
    {
        // 1.00 distance = 100 ticks x 1 = 100 per lot; 25 / 100 = 0.25 lots.
        var result = PositionSizer.Calculate(Spec(), 100m, 99m, 25m);

        Assert.True(result.CanTrade);
        Assert.Equal(0.25m, result.Volume);
        Assert.Equal(25m, result.EstimatedLoss);
        Assert.Equal("RISK_BUDGET_OK", result.ReasonCode);
    }

    [Fact]
    public void VolumeIsFlooredToVolumeStep()
    {
        // raw 0.275 -> 0.27, never rounded up.
        var result = PositionSizer.Calculate(Spec(), 100m, 99m, 27.5m);

        Assert.Equal(0.27m, result.Volume);
        Assert.Equal(27m, result.EstimatedLoss);
    }

    [Fact]
    public void CostsAreIncludedInLossPerLot()
    {
        // 100 + 10 costs = 110 per lot; 25 / 110 = 0.227 -> 0.22.
        var result = PositionSizer.Calculate(Spec(), 100m, 99m, 25m, estimatedCostsPerLot: 10m);

        Assert.Equal(0.22m, result.Volume);
        Assert.Equal(24.2m, result.EstimatedLoss);
    }

    [Theory]
    [InlineData(100, 99, 25)]
    [InlineData(100, 99.37, 2.5)]
    [InlineData(2000, 1990, 1000)]
    [InlineData(100, 101.13, 17.77)]
    public void EstimatedLossNeverExceedsBudget(decimal entry, decimal stop, decimal risk)
    {
        var result = PositionSizer.Calculate(Spec(), entry, stop, risk, estimatedCostsPerLot: 0.7m);

        Assert.True(result.CanTrade);
        Assert.True(result.EstimatedLoss <= risk);
    }

    [Fact]
    public void CoarseVolumeStepIsRespected()
    {
        var spec = Spec(minimumVolume: 0.1m, volumeStep: 0.1m);
        var result = PositionSizer.Calculate(spec, 100m, 99m, 29m);

        Assert.Equal(0.2m, result.Volume);
    }

    [Fact]
    public void BudgetBelowMinimumVolumeIsRejected()
    {
        var result = PositionSizer.Calculate(Spec(), 100m, 99m, 0.99m);

        Assert.False(result.CanTrade);
        Assert.Equal("MIN_VOLUME_EXCEEDS_RISK_BUDGET", result.ReasonCode);
    }

    [Fact(Skip = "Known bug (audit #1): zero stop distance with costs sizes to riskBudget / costs. Fix in step 3.")]
    public void ZeroStopDistanceWithCostsIsRejected()
    {
        var result = PositionSizer.Calculate(Spec(), 100m, 100m, 25m, estimatedCostsPerLot: 0.05m);
        Assert.False(result.CanTrade);
    }

    [Fact(Skip = "Known gap (audit #1): no minimum stop distance / StopsLevelPoints check. Fix in step 3.")]
    public void StopInsideBrokerStopsLevelIsRejected()
    {
        var spec = Spec() with { StopsLevelPoints = 50m };
        var result = PositionSizer.Calculate(spec, 100m, 99.9m, 25m); // 10 points < 50
        Assert.False(result.CanTrade);
    }
}
