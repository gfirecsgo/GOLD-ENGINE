using GoldEngine.Core;

namespace GoldEngine.Risk;

public sealed record SizingResult(bool CanTrade, decimal Volume, decimal EstimatedLoss, string ReasonCode);

public static class PositionSizer
{
    /// <summary>
    /// Calculates a conservative volume using tick value per one lot, expressed in the account currency.
    /// Estimated costs must be supplied explicitly per one lot and should include all modeled costs.
    /// This method does not perform currency conversion or margin validation.
    /// </summary>
    public static SizingResult Calculate(
        InstrumentSpecification spec,
        TradeSide side,
        decimal entry,
        decimal stop,
        decimal riskBudget,
        decimal estimatedCostsPerLot)
    {
        if (!spec.IsValid || (side != TradeSide.Buy && side != TradeSide.Sell) ||
            entry <= 0 || stop <= 0 || riskBudget <= 0 || estimatedCostsPerLot < 0)
            return new(false, 0m, 0m, "INVALID_INPUT");

        // A stop on the wrong side of the entry is invalid, not merely a larger absolute distance.
        if ((side == TradeSide.Buy && stop >= entry) ||
            (side == TradeSide.Sell && stop <= entry))
            return new(false, 0m, 0m, "INVALID_STOP_PRICE");

        var distance = Math.Abs(entry - stop);
        var ticks = decimal.Ceiling(distance / spec.TickSize);
        var lossPerLot = ticks * spec.TickValue + estimatedCostsPerLot;

        if (lossPerLot <= 0)
            return new(false, 0m, 0m, "INVALID_LOSS_MODEL");

        var rawVolume = riskBudget / lossPerLot;
        if (rawVolume < spec.MinimumVolume)
            return new(false, 0m, 0m, "MIN_VOLUME_EXCEEDS_RISK_BUDGET");

        // Volume steps are anchored at the broker's minimum volume, not assumed to start at zero.
        var additionalSteps = decimal.Floor((rawVolume - spec.MinimumVolume) / spec.VolumeStep);
        var volume = spec.MinimumVolume + (additionalSteps * spec.VolumeStep);
        var estimatedLoss = volume * lossPerLot;

        if (estimatedLoss > riskBudget)
            return new(false, 0m, 0m, "ROUNDED_VOLUME_EXCEEDS_RISK_BUDGET");

        return new(true, volume, estimatedLoss, "RISK_BUDGET_OK");
    }
}
