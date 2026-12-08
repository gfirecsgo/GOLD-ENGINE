using GoldEngine.Core;
using GoldEngine.Costurada;
using GoldEngine.Fimathe;
using GoldEngine.Risk;
using GoldEngine.Strategy;

namespace GoldEngine.Tests;

public sealed class DecisionAuditTests
{
    [Fact]
    public void FimatheDecisionAuditCapturesUtcInputsRulesReasonAndVersion()
    {
        var audit = new InMemoryDecisionAuditLog();
        var clock = new FixedTimeProvider(TestData.T0.AddHours(2));
        var service = new StrategyDecisionService(new FimatheAnalyzer(), audit, clock, "config-2026.12.08");
        var context = new FimatheContext(
            new ReferenceChannel(2000m, 2010m),
            true, false, true, true, true, true);

        var decision = service.Evaluate(context);

        var record = Assert.Single(audit.Records);
        Assert.Equal(DecisionStatus.NoTrade, decision.Status);
        Assert.Equal(TestData.T0.AddHours(2), record.TimestampUtc);
        Assert.Equal(TimeSpan.Zero, record.TimestampUtc.Offset);
        Assert.Equal("FIMATHE", record.Operation);
        Assert.Contains("PriceInsideNeutralZone", record.InputsJson);
        Assert.Contains("2000", record.InputsJson);
        Assert.Contains("E-1", record.RuleIds);
        Assert.Contains("ZN-1", record.RuleIds);
        Assert.Equal("FIMATHE_SIGNAL_ENGINE_PENDING", record.ReasonCode);
        Assert.Equal(DecisionStatus.NoTrade, record.Status);
        Assert.Equal("config-2026.12.08", record.ConfigurationVersion);
    }

    [Fact]
    public void CosturadaRiskRejectionIsAuditedWithFullDecisionInputs()
    {
        var audit = new InMemoryDecisionAuditLog();
        var service = new StrategyDecisionService(
            new FimatheAnalyzer(),
            audit,
            new FixedTimeProvider(TestData.T0),
            "paper-config-v3");
        var engine = new CosturadaEngine("TEST.SYM");
        engine.OnStopHit(new StopEvent("TEST.SYM", TradeSide.Buy, 99m, TestData.T0));
        var candidate = CosturadaEngineTests.Candidate(TradeSide.Sell);
        var limits = new RiskLimits(10m, 1, 2);
        var snapshot = new RiskSnapshot(0m, 0m, 0, 0);
        var risk = new PreTradeRequest(TestData.Spec(), TradeSide.Sell, 100m, 101m, 2.5m);

        var decision = service.EvaluateCosturada(engine, candidate, limits, snapshot, risk);

        var record = Assert.Single(audit.Records);
        Assert.Equal(DecisionStatus.NoTrade, decision.Status);
        Assert.Equal("COSTURADA_RULES_PENDING", record.ReasonCode);
        Assert.Equal("COSTURADA", record.Operation);
        Assert.Contains("TEST.SYM", record.InputsJson);
        Assert.Contains("RiskRequest", record.InputsJson);
        Assert.Contains("C-3", record.RuleIds);
        Assert.Contains("C-4", record.RuleIds);
        Assert.Equal("paper-config-v3", record.ConfigurationVersion);
        Assert.Equal(TestData.T0, record.TimestampUtc);
    }

    [Fact]
    public void AuditFailurePreventsDecisionFromBeingReturned()
    {
        var service = new StrategyDecisionService(
            new FimatheAnalyzer(),
            new ThrowingAuditLog(),
            new FixedTimeProvider(TestData.T0),
            "test-config");
        var context = new FimatheContext(new ReferenceChannel(2000m, 2010m), true, false, true, true, true, true);

        Assert.Throws<InvalidOperationException>(() => service.Evaluate(context));
    }

    [Fact]
    public void AuditLogRejectsNonUtcTimestampsAndMissingRuleIds()
    {
        var audit = new InMemoryDecisionAuditLog();
        var invalidTime = new DecisionAuditRecord(
            new DateTimeOffset(2026, 1, 5, 10, 0, 0, TimeSpan.FromHours(1)),
            "FIMATHE", "{}", ["E-1"], "NO_TRADE", DecisionStatus.NoTrade, "test");

        Assert.Throws<ArgumentException>(() => audit.Append(invalidTime));

        var missingRules = invalidTime with
        {
            TimestampUtc = TestData.T0,
            RuleIds = []
        };
        Assert.Throws<ArgumentException>(() => audit.Append(missingRules));
        Assert.Empty(audit.Records);
    }

    private sealed class ThrowingAuditLog : IDecisionAuditLog
    {
        public void Append(DecisionAuditRecord record) =>
            throw new InvalidOperationException("Synthetic audit sink failure.");
    }
}
