using GoldEngine.Core;

namespace GoldEngine.Costurada;

public enum CosturadaState
{
    Idle,
    AwaitingQualifiedOppositeSetup
}

public sealed record CosturadaCandidate(
    TradeSide ProposedSide,
    bool ClosedCandleConfirmedBeyondNeutralZone,
    bool OppositeFimatheEntryRuleValidated);

public sealed record CosturadaEvaluation(
    bool IsEligible,
    string ReasonCode,
    string Explanation,
    TradeSide? EligibleSide = null);

/// <summary>
/// Validates a possible Costurada setup after a stopped position.
/// A stop hit never creates or submits an opposite trade.
/// </summary>
public sealed class CosturadaEngine
{
    private TradeSide? _stoppedSide;

    public CosturadaState State { get; private set; } = CosturadaState.Idle;

    public void OnStopHit(TradeSide stoppedPositionSide)
    {
        _stoppedSide = stoppedPositionSide;
        State = CosturadaState.AwaitingQualifiedOppositeSetup;
    }

    public CosturadaEvaluation Evaluate(CosturadaCandidate candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);

        if (State != CosturadaState.AwaitingQualifiedOppositeSetup || _stoppedSide is null)
            return new(false, "COSTURADA_NO_PRIOR_STOP",
                "There is no stopped position awaiting a Costurada setup.");

        var expectedSide = _stoppedSide == TradeSide.Buy ? TradeSide.Sell : TradeSide.Buy;
        if (candidate.ProposedSide != expectedSide)
            return new(false, "COSTURADA_WRONG_DIRECTION",
                "The candidate is not opposite to the stopped position.");

        if (!candidate.ClosedCandleConfirmedBeyondNeutralZone)
            return new(false, "COSTURADA_ZN_NOT_CONFIRMED",
                "The required closed-candle confirmation beyond the neutral zone is missing.");

        if (!candidate.OppositeFimatheEntryRuleValidated)
            return new(false, "COSTURADA_ENTRY_NOT_VALIDATED",
                "The independent opposite-side Fimathe entry rule is not validated.");

        State = CosturadaState.Idle;
        _stoppedSide = null;
        return new(true, "COSTURADA_SETUP_QUALIFIED",
            "The opposite setup passed the configured validation gates. This is only an eligible signal, not an order.",
            expectedSide);
    }
}
