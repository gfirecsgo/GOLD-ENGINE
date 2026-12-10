using System.Globalization;
using GoldEngine.Core;
using static GoldEngine.Tests.TestData;

namespace GoldEngine.Tests;

public sealed class InstrumentSpecificationVolumeAndTickValueTests
{
    // Synthetic TEST.SYM grid: min 0.05, step 0.02, max 0.11 -> 0.05, 0.07, 0.09, 0.11.
    private static readonly InstrumentSpecification Grid =
        Spec(minimumVolume: 0.05m, volumeStep: 0.02m) with { MaximumVolume = 0.11m };

    [Theory]
    [InlineData("0.05", true)]
    [InlineData("0.07", true)]
    [InlineData("0.11", true)]
    [InlineData("0.03", false)] // below minimum
    [InlineData("0.06", false)] // multiple of step, not of min + k * step
    [InlineData("0.08", false)]
    [InlineData("0.13", false)] // on grid, above maximum
    [InlineData("0", false)]
    [InlineData("-0.05", false)]
    public void IsTradableVolumeUsesMinimumAnchoredGridAndMaximum(string volume, bool expected) =>
        Assert.Equal(expected, Grid.IsTradableVolume(Parse(volume)));

    [Fact]
    public void IsTradableVolumeHasNoUpperBoundWithoutMaximum() =>
        Assert.True((Grid with { MaximumVolume = null }).IsTradableVolume(1.01m));

    [Theory]
    [InlineData("0.04", "0")]
    [InlineData("0.05", "0.05")]
    [InlineData("0.069", "0.05")]
    [InlineData("0.07", "0.07")]
    [InlineData("0.2", "0.19")] // maximum is not applied here
    public void FloorToVolumeStepLandsOnMinimumAnchoredGrid(string volume, string expected) =>
        Assert.Equal(Parse(expected), Grid.FloorToVolumeStep(Parse(volume)));

    [Theory]
    [InlineData("0.069")]
    [InlineData("0.5")]
    [InlineData("0.11")]
    public void FlooredVolumeWithinMaximumIsTradable(string volume)
    {
        var floored = Grid.FloorToVolumeStep(Parse(volume));
        var capped = floored > Grid.MaximumVolume ? Grid.FloorToVolumeStep(Grid.MaximumVolume!.Value) : floored;

        Assert.True(Grid.IsTradableVolume(capped));
    }

    [Fact]
    public void LossTickValueFallsBackToTickValue()
    {
        Assert.Equal(1m, Spec().LossTickValue);
        Assert.Equal(1.25m, (Spec() with { TickValueLoss = 1.25m }).LossTickValue);
    }

    private static decimal Parse(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);
}
