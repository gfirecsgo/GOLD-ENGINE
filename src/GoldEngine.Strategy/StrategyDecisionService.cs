using GoldEngine.Core;
using GoldEngine.Costurada;
using GoldEngine.Fimathe;
using GoldEngine.Risk;

namespace GoldEngine.Strategy;

/// <summary>
/// Coordinates the strategy layer. It deliberately fails closed while
/// Fimathe entry and Costurada rules remain unvalidated.
/// </summary>
public sealed class StrategyDecisionService(FimatheAnalyzer analyzer)
{
    public Decision Evaluate(FimatheContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return analyzer.Evaluate(context);
    }

    /// <summary>
    /// Final Costurada decision: the engine must find the setup eligible AND
    /// the independent risk gate must approve it (knowledge base C-3e).
    /// Either failure returns NoTrade. The result is a simulated intent only.
    /// </summary>
    public static Decision EvaluateCosturada(
        CosturadaEngine engine,
        CosturadaCandidate candidate,
        RiskLimits limits,
        RiskSnapshot snapshot,
        PreTradeRequest risk,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(engine);
        ArgumentNullException.ThrowIfNull(risk);

        var costurada = engine.Evaluate(candidate);
        if (!costurada.IsEligible)
            return new(DecisionStatus.NoTrade, costurada.ReasonCode, costurada.Explanation);

        if (risk.Side != costurada.EligibleSide || risk.Spec.Symbol != engine.Symbol)
            return new(DecisionStatus.NoTrade, "COSTURADA_RISK_REQUEST_MISMATCH",
                "The risk request does not match the eligible Costurada side or symbol.");

        var gate = PreTradeRisk.Evaluate(limits, snapshot, risk);
        if (!gate.Approved)
            return new(DecisionStatus.NoTrade, gate.ReasonCode, gate.Explanation);

        var intent = new TradeIntent(
            engine.Symbol, risk.Side, risk.Entry, risk.Stop, null, gate.Volume, now,
            "COSTURADA", "Costurada setup qualified and risk approved (simulation only).");

        return new(DecisionStatus.Approved, "COSTURADA_RISK_APPROVED", intent.Explanation, intent);
    }
}
