using GoldEngine.Core;
using GoldEngine.Costurada;

namespace GoldEngine.Tests;

public sealed class CosturadaEngineTests
{
    private static CosturadaCandidate Qualified(TradeSide side) => new(side, true, true);

    [Fact]
    public void NewEngineIsIdle()
    {
        Assert.Equal(CosturadaState.Idle, new CosturadaEngine().State);
    }

    [Fact]
    public void FullyValidatedCandidateWithoutPriorStopIsRejected()
    {
        var result = new CosturadaEngine().Evaluate(Qualified(TradeSide.Sell));

        Assert.False(result.IsEligible);
        Assert.Equal("COSTURADA_NO_PRIOR_STOP", result.ReasonCode);
        Assert.Null(result.EligibleSide);
    }

    [Fact]
    public void StoppedSellQualifiesOnlyABuy()
    {
        var engine = new CosturadaEngine();
        engine.OnStopHit(TradeSide.Sell);

        var result = engine.Evaluate(Qualified(TradeSide.Buy));

        Assert.True(result.IsEligible);
        Assert.Equal(TradeSide.Buy, result.EligibleSide);
    }

    [Theory]
    [InlineData(TradeSide.Buy)]
    [InlineData(TradeSide.Sell)]
    public void SameDirectionAsStoppedPositionIsRejected(TradeSide stopped)
    {
        var engine = new CosturadaEngine();
        engine.OnStopHit(stopped);

        var result = engine.Evaluate(Qualified(stopped));

        Assert.False(result.IsEligible);
        Assert.Equal("COSTURADA_WRONG_DIRECTION", result.ReasonCode);
    }

    [Fact]
    public void RejectedCandidateKeepsEngineAwaiting()
    {
        var engine = new CosturadaEngine();
        engine.OnStopHit(TradeSide.Buy);

        engine.Evaluate(new CosturadaCandidate(TradeSide.Sell, false, true));
        engine.Evaluate(Qualified(TradeSide.Buy));

        Assert.Equal(CosturadaState.AwaitingQualifiedOppositeSetup, engine.State);
        Assert.True(engine.Evaluate(Qualified(TradeSide.Sell)).IsEligible);
    }

    [Fact]
    public void BothConfirmationsMissingReportsNeutralZoneFirst()
    {
        var engine = new CosturadaEngine();
        engine.OnStopHit(TradeSide.Buy);

        var result = engine.Evaluate(new CosturadaCandidate(TradeSide.Sell, false, false));

        Assert.Equal("COSTURADA_ZN_NOT_CONFIRMED", result.ReasonCode);
    }

    [Fact]
    public void NullCandidateThrows()
    {
        Assert.Throws<ArgumentNullException>(() => new CosturadaEngine().Evaluate(null!));
    }

    [Fact]
    public void EligibleResultIsSignalOnly()
    {
        // The evaluation type carries no volume, price or order: it cannot be executed directly.
        var props = typeof(CosturadaEvaluation).GetProperties().Select(p => p.Name).ToArray();
        Assert.DoesNotContain("Volume", props);
        Assert.DoesNotContain("Intent", props);
    }
}
