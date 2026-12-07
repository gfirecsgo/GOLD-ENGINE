using GoldEngine.Core;

namespace GoldEngine.Risk;

public sealed record SizingResult(bool CanTrade, decimal Volume, decimal EstimatedLoss, string ReasonCode);

public static class PositionSizer
{
    public static SizingResult Calculate(
        InstrumentSpecification spec,
        decimal entry,
        decimal stop,
        decimal riskBudget,
        decimal estimatedCostsPerLot = 0m)
    {
        if (!spec.IsValid || entry <= 0 || stop <= 0 || riskBudget <= 0 ||
            estimatedCostsPerLot < 0)
            return new(false, 0m, 0m, "INVALID_INPUT");

        var distance = Math.Abs(entry - stop);
        var ticks = distance / spec.TickSize;
        var lossPerLot = ticks * spec.TickValue + estimatedCostsPerLot;

        if (lossPerLot <= 0)
            return new(false, 0m, 0m, "INVALID_LOSS_MODEL");

        var rawVolume = riskBudget / lossPerLot;
        var steps = decimal.Floor(rawVolume / spec.VolumeStep);
        var volume = steps * spec.VolumeStep;

        if (volume < spec.MinimumVolume)
            return new(false, 0m, 0m, "MIN_VOLUME_EXCEEDS_RISK_BUDGET");

        var estimatedLoss = volume * lossPerLot;
        return new(true, volume, estimatedLoss, "RISK_BUDGET_OK");
    }
}
