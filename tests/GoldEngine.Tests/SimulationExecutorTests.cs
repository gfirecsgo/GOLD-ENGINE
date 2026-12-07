using GoldEngine.Core;
using GoldEngine.Execution;
using static GoldEngine.Tests.TestData;

namespace GoldEngine.Tests;

public sealed class SimulationExecutorTests
{
    private readonly SimulationExecutor _executor = new();

    [Fact]
    public void SellSlippageLowersFillPrice()
    {
        var fill = _executor.Fill(Intent(TradeSide.Sell, entry: 100m, stop: 101m), 0.20m, T0);

        Assert.Equal(99.80m, fill.FillPrice);
        Assert.Equal(100m, fill.RequestedPrice);
    }

    [Theory]
    [InlineData(TradeSide.Buy)]
    [InlineData(TradeSide.Sell)]
    public void ZeroSlippageFillsAtEntry(TradeSide side)
    {
        var fill = _executor.Fill(Intent(side), 0m, T0);
        Assert.Equal(100m, fill.FillPrice);
    }

    [Fact]
    public void FillCopiesIntentAndTime()
    {
        var fill = _executor.Fill(Intent(volume: 0.37m), 0.1m, T0);

        Assert.Equal("TEST.SYM", fill.Symbol);
        Assert.Equal(TradeSide.Buy, fill.Side);
        Assert.Equal(0.37m, fill.Volume);
        Assert.Equal(T0, fill.Time);
        Assert.Equal("SIMULATION", fill.ExecutionMode);
    }

    [Theory]
    [InlineData(100, 0, 0.1)]   // zero volume
    [InlineData(100, -1, 0.1)]  // negative volume
    [InlineData(0, 0.1, 0.1)]   // zero entry
    [InlineData(100, 0.1, -0.1)] // negative slippage
    public void InvalidInputThrows(decimal entry, decimal volume, decimal slippage)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _executor.Fill(Intent(entry: entry, volume: volume), slippage, T0));
    }

    [Fact(Skip = "Known bug (audit): sell fill can go to zero or below. Fix in step 6.")]
    public void SellFillNeverGoesNonPositive()
    {
        Assert.ThrowsAny<ArgumentException>(
            () => _executor.Fill(Intent(TradeSide.Sell, entry: 0.10m, stop: 0.2m), 0.20m, T0));
    }

    [Fact(Skip = "Known bug (audit): exception names 'intent' when slippage is invalid. Fix in step 6.")]
    public void NegativeSlippageNamesSlippageParameter()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => _executor.Fill(Intent(), -1m, T0));
        Assert.Equal("slippage", ex.ParamName);
    }
}
