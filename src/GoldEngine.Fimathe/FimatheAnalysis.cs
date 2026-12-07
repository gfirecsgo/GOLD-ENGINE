using GoldEngine.Core;

namespace GoldEngine.Fimathe;

public sealed record ReferenceChannel(decimal Low, decimal High)
{
    public decimal Width => High - Low;
    public decimal Midpoint => Low + (Width / 2m);
    public bool IsValid => Low > 0 && High > Low;
}

public sealed record FimatheContext(
    ReferenceChannel? Channel,
    bool NeutralZoneConfirmed,
    bool TrendConfirmed,
    bool EntryRuleValidated,
    bool CosturadaRuleValidated);

public sealed class FimatheAnalyzer
{
    // Deliberately fail-closed: no signal until the exact Fimathe rule set
    // and its chart examples have been validated and implemented.
    public Decision Evaluate(FimatheContext context)
    {
        if (context.Channel is null || !context.Channel.IsValid)
            return new(DecisionStatus.NoTrade, "FIMATHE_CHANNEL_UNDEFINED",
                "No valid Canal de Referência is available.");

        if (!context.TrendConfirmed)
            return new(DecisionStatus.NoTrade, "FIMATHE_TREND_UNCONFIRMED",
                "Trend context is not confirmed.");

        if (context.NeutralZoneConfirmed)
            return new(DecisionStatus.NoTrade, "FIMATHE_NEUTRAL_ZONE",
                "Price is inside the no-trade Zona Neutra.");

        if (!context.EntryRuleValidated)
            return new(DecisionStatus.NoTrade, "FIMATHE_RULES_UNVALIDATED",
                "Entry rules are not yet fully validated against primary course material.");

        return new(DecisionStatus.NoTrade, "FIMATHE_SIGNAL_ENGINE_PENDING",
            "The exact entry trigger is intentionally not implemented yet.");
    }
}
