using GoldEngine.Core;

namespace GoldEngine.PositionManager;

public sealed record PositionState(
    string Symbol,
    TradeSide Side,
    decimal EntryPrice,
    decimal StopPrice,
    decimal Volume,
    DateTimeOffset OpenedAt,
    bool IsOpen);

public static class PositionRules
{
    public static bool IsStopHit(PositionState position, Candle candle) =>
        position.Side == TradeSide.Buy
            ? candle.Low <= position.StopPrice
            : candle.High >= position.StopPrice;

    // A stop hit closes a position in simulation; it never creates a reverse position.
}
