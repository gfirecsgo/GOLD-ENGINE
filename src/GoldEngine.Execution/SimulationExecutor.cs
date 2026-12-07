using GoldEngine.Core;

namespace GoldEngine.Execution;

public sealed record SimulatedFill(
    string Symbol,
    TradeSide Side,
    decimal RequestedPrice,
    decimal FillPrice,
    decimal Volume,
    DateTimeOffset Time,
    string ExecutionMode);

/// <summary>
/// Local simulation only. This class has no broker connector and cannot submit orders.
/// </summary>
public sealed class SimulationExecutor
{
    public SimulatedFill Fill(TradeIntent intent, decimal slippage, DateTimeOffset fillTime)
    {
        if (intent.Volume <= 0 || intent.EntryPrice <= 0 || slippage < 0)
            throw new ArgumentOutOfRangeException(nameof(intent));

        var fillPrice = intent.Side == TradeSide.Buy
            ? intent.EntryPrice + slippage
            : intent.EntryPrice - slippage;

        return new SimulatedFill(
            intent.Symbol, intent.Side, intent.EntryPrice, fillPrice,
            intent.Volume, fillTime, "SIMULATION");
    }
}
