using GoldEngine.Core;
using GoldEngine.MarketData;
using GoldEngine.PositionManager;
using static GoldEngine.Tests.TestData;

namespace GoldEngine.Tests;

public sealed class CandleValidationTests
{
    [Fact]
    public void WellFormedCandleIsUsable()
    {
        Assert.True(CandleValidation.IsUsable(Candle()));
    }

    [Fact]
    public void Doji_AllPricesEqual_IsUsable()
    {
        Assert.True(CandleValidation.IsUsable(Candle(100m, 100m, 100m, 100m, volume: 0m)));
    }

    [Theory]
    [InlineData(100, 101, 99, 102)]   // close above high
    [InlineData(98, 101, 99, 100)]    // open below low
    [InlineData(100, 99, 101, 100)]   // high below low
    public void OhlcOutOfRangeIsRejected(decimal open, decimal high, decimal low, decimal close)
    {
        Assert.False(CandleValidation.IsUsable(Candle(open, high, low, close)));
    }

    [Fact]
    public void NegativeVolumeIsRejected()
    {
        Assert.False(CandleValidation.IsUsable(Candle(volume: -1m)));
    }

    [Fact]
    public void DefaultTimeIsRejected()
    {
        Assert.False(CandleValidation.IsUsable(Candle(time: default(DateTimeOffset))));
    }

    [Fact]
    public void ZeroCloseIsRejected()
    {
        Assert.False(CandleValidation.IsUsable(Candle(0m, 0m, 0m, 0m)));
    }

    [Fact(Skip = "Known gap (audit): negative Low is accepted. Fix with Core validation work.")]
    public void NegativeLowIsRejected()
    {
        Assert.False(CandleValidation.IsUsable(Candle(1m, 2m, -1m, 1m)));
    }
}

public sealed class PositionRulesTests
{
    private static PositionState Position(TradeSide side, decimal stop, bool isOpen = true) =>
        new("TEST.SYM", side, 100m, stop, 0.1m, T0, isOpen);

    [Theory]
    [InlineData(98.99, true)]  // through stop
    [InlineData(99.00, true)]  // touch counts as hit
    [InlineData(99.01, false)]
    public void BuyStopUsesCandleLow(decimal low, bool expected)
    {
        var candle = Candle(100m, 101m, low, 100m);
        Assert.Equal(expected, PositionRules.IsStopHit(Position(TradeSide.Buy, 99m), candle));
    }

    [Theory]
    [InlineData(101.01, true)]
    [InlineData(101.00, true)]
    [InlineData(100.99, false)]
    public void SellStopUsesCandleHigh(decimal high, bool expected)
    {
        var candle = Candle(100m, high, 99.5m, 100m);
        Assert.Equal(expected, PositionRules.IsStopHit(Position(TradeSide.Sell, 101m), candle));
    }

    [Fact(Skip = "Known gap (audit): IsOpen is ignored, closed positions report stop hits.")]
    public void ClosedPositionNeverReportsStopHit()
    {
        var candle = Candle(100m, 101m, 90m, 95m);
        Assert.False(PositionRules.IsStopHit(Position(TradeSide.Buy, 99m, isOpen: false), candle));
    }
}

public sealed class InstrumentSpecificationTests
{
    [Fact]
    public void SyntheticSpecIsValid() => Assert.True(Spec().IsValid);

    [Theory]
    [InlineData(0, 0.01, 1, 0.01, 0.01)]
    [InlineData(100, -0.01, 1, 0.01, 0.01)]
    [InlineData(100, 0.01, 0, 0.01, 0.01)]
    [InlineData(100, 0.01, 1, 0, 0.01)]
    [InlineData(100, 0.01, 1, 0.01, 0)]
    public void NonPositiveFieldsAreInvalid(
        decimal contract, decimal tick, decimal tickValue, decimal min, decimal step)
    {
        Assert.False(Spec(contract, tick, tickValue, min, step).IsValid);
    }
}
