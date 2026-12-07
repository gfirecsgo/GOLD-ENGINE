using GoldEngine.Core;
using GoldEngine.Costurada;
using GoldEngine.Execution;
using GoldEngine.Fimathe;
using GoldEngine.MarketData;
using GoldEngine.Risk;

namespace GoldEngine.Tests;

public sealed class TradingSafetyTests
{
    [Fact]
    public void InvalidCandleIsRejected()
    {
        var candle = new Candle(DateTimeOffset.UtcNow, 100m, 95m, 98m, 97m, 1m);
        Assert.False(CandleValidation.IsUsable(candle));
    }

    [Fact]
    public void FimatheAnalyzerFailsClosedWhenEntryRuleIsNotValidated()
    {
        var analyzer = new FimatheAnalyzer();
        var context = new FimatheContext(
            new ReferenceChannel(2000m, 2010m),
            NeutralZoneConfirmed: false,
            TrendConfirmed: true,
            EntryRuleValidated: false,
            CosturadaRuleValidated: false);

        var decision = analyzer.Evaluate(context);

        Assert.Equal(DecisionStatus.NoTrade, decision.Status);
        Assert.Equal("FIMATHE_RULES_UNVALIDATED", decision.ReasonCode);
    }

    [Fact]
    public void StopHitAloneDoesNotCreateCosturadaSignal()
    {
        var engine = new CosturadaEngine();
        engine.OnStopHit(TradeSide.Buy);

        Assert.Equal(CosturadaState.AwaitingQualifiedOppositeSetup, engine.State);
        var result = engine.Evaluate(new CosturadaCandidate(
            TradeSide.Sell,
            ClosedCandleConfirmedBeyondNeutralZone: false,
            OppositeFimatheEntryRuleValidated: true));

        Assert.False(result.IsEligible);
        Assert.Equal("COSTURADA_ZN_NOT_CONFIRMED", result.ReasonCode);
    }

    [Fact]
    public void CosturadaRequiresIndependentOppositeEntryValidation()
    {
        var engine = new CosturadaEngine();
        engine.OnStopHit(TradeSide.Buy);

        var result = engine.Evaluate(new CosturadaCandidate(
            TradeSide.Sell,
            ClosedCandleConfirmedBeyondNeutralZone: true,
            OppositeFimatheEntryRuleValidated: false));

        Assert.False(result.IsEligible);
        Assert.Equal("COSTURADA_ENTRY_NOT_VALIDATED", result.ReasonCode);
    }

    [Fact]
    public void QualifiedCosturadaIsSignalOnlyAndCanBeConsumedOnce()
    {
        var engine = new CosturadaEngine();
        engine.OnStopHit(TradeSide.Buy);

        var candidate = new CosturadaCandidate(
            TradeSide.Sell,
            ClosedCandleConfirmedBeyondNeutralZone: true,
            OppositeFimatheEntryRuleValidated: true);

        var result = engine.Evaluate(candidate);

        Assert.True(result.IsEligible);
        Assert.Equal(TradeSide.Sell, result.EligibleSide);
        Assert.Equal(CosturadaState.Idle, engine.State);
        Assert.False(engine.Evaluate(candidate).IsEligible);
    }

    [Fact]
    public void DailyLossIncludesUnrealizedPnl()
    {
        var limits = new RiskLimits(10m, 1, 2);
        var snapshot = new RiskSnapshot(-6m, -4m, 1, 0);

        var result = RiskGuard.Evaluate(limits, snapshot);

        Assert.False(result.Approved);
        Assert.Equal("RISK_DAILY_LOSS_LIMIT", result.ReasonCode);
    }

    [Fact]
    public void PositionSizerRejectsWhenMinimumVolumeExceedsRiskBudget()
    {
        var spec = new InstrumentSpecification("XAUUSD", 100m, 0.01m, 1m, 0.01m, 0.01m);
        var result = PositionSizer.Calculate(spec, 2000m, 1990m, 2.50m);

        Assert.False(result.CanTrade);
        Assert.Equal("MIN_VOLUME_EXCEEDS_RISK_BUDGET", result.ReasonCode);
    }

    [Fact]
    public void SimulationExecutorAppliesSlippageWithoutBrokerRouting()
    {
        var executor = new SimulationExecutor();
        var intent = new TradeIntent(
            "XAUUSD", TradeSide.Buy, 2000m, 1995m, null, 0.01m,
            DateTimeOffset.UtcNow, "TEST", "Unit test simulated intent.");

        var fill = executor.Fill(intent, 0.20m, DateTimeOffset.UtcNow);

        Assert.Equal(2000.20m, fill.FillPrice);
        Assert.Equal("SIMULATION", fill.ExecutionMode);
    }
}
