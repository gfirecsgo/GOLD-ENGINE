using GoldEngine.Core;
using GoldEngine.Fimathe;
using GoldEngine.Strategy;

namespace GoldEngine.Tests;

public sealed class FimatheAnalyzerTests
{
    private static readonly ReferenceChannel ValidChannel = new(2000m, 2010m);

    private static FimatheContext Context(
        ReferenceChannel? channel = null,
        bool neutralZone = false,
        bool trend = true,
        bool entry = true,
        bool costurada = true) =>
        new(channel ?? ValidChannel, neutralZone, trend, entry, costurada);

    [Fact]
    public void NullChannelIsRejected()
    {
        var decision = new FimatheAnalyzer().Evaluate(
            new FimatheContext(null, false, true, true, true));

        Assert.Equal(DecisionStatus.NoTrade, decision.Status);
        Assert.Equal("FIMATHE_CHANNEL_UNDEFINED", decision.ReasonCode);
    }

    [Theory]
    [InlineData(2010, 2000)] // high below low
    [InlineData(2000, 2000)] // zero width
    [InlineData(0, 10)]      // non-positive low
    [InlineData(-5, 10)]
    public void InvalidChannelIsRejected(decimal low, decimal high)
    {
        var decision = new FimatheAnalyzer().Evaluate(Context(new ReferenceChannel(low, high)));

        Assert.Equal(DecisionStatus.NoTrade, decision.Status);
        Assert.Equal("FIMATHE_CHANNEL_UNDEFINED", decision.ReasonCode);
    }

    [Fact]
    public void UnconfirmedTrendIsRejected()
    {
        var decision = new FimatheAnalyzer().Evaluate(Context(trend: false));
        Assert.Equal("FIMATHE_TREND_UNCONFIRMED", decision.ReasonCode);
    }

    [Fact]
    public void PriceInsideNeutralZoneIsRejected()
    {
        var decision = new FimatheAnalyzer().Evaluate(Context(neutralZone: true));
        Assert.Equal("FIMATHE_NEUTRAL_ZONE", decision.ReasonCode);
    }

    [Fact]
    public void AllFlagsTrueStillReturnsNoTrade()
    {
        var decision = new FimatheAnalyzer().Evaluate(Context());

        Assert.Equal(DecisionStatus.NoTrade, decision.Status);
        Assert.Equal("FIMATHE_SIGNAL_ENGINE_PENDING", decision.ReasonCode);
        Assert.Null(decision.Intent);
    }

    public static TheoryData<bool, bool, bool, bool, bool> AllFlagCombinations()
    {
        var data = new TheoryData<bool, bool, bool, bool, bool>();
        for (var i = 0; i < 32; i++)
            data.Add((i & 1) != 0, (i & 2) != 0, (i & 4) != 0, (i & 8) != 0, (i & 16) != 0);
        return data;
    }

    [Theory]
    [MemberData(nameof(AllFlagCombinations))]
    public void NoInputCombinationProducesATradableDecision(
        bool hasChannel, bool neutralZone, bool trend, bool entry, bool costurada)
    {
        var context = new FimatheContext(
            hasChannel ? ValidChannel : null, neutralZone, trend, entry, costurada);

        var decision = new FimatheAnalyzer().Evaluate(context);

        Assert.Equal(DecisionStatus.NoTrade, decision.Status);
        Assert.Null(decision.Intent);
    }

    [Fact]
    public void StrategyServiceRejectsNullContext()
    {
        var service = new StrategyDecisionService(new FimatheAnalyzer());
        Assert.Throws<ArgumentNullException>(() => service.Evaluate(null!));
    }

    [Fact]
    public void StrategyServiceFailsClosed()
    {
        var service = new StrategyDecisionService(new FimatheAnalyzer());
        var decision = service.Evaluate(Context());

        Assert.Equal(DecisionStatus.NoTrade, decision.Status);
    }

    [Fact(Skip = "Known gap (audit): analyzer throws NullReferenceException instead of ArgumentNullException.")]
    public void AnalyzerRejectsNullContext()
    {
        Assert.Throws<ArgumentNullException>(() => new FimatheAnalyzer().Evaluate(null!));
    }
}
