using GoldEngine.Accounting;
using GoldEngine.Core;
using GoldEngine.MarketData;

namespace GoldEngine.Backtesting;

/// <summary>Summary returned after replaying candles through a caller-supplied simulation callback.</summary>
public sealed record FinancialBacktestResult(int CandlesProcessed, AccountingReport Accounting);

/// <summary>
/// Connects validated historical candle replay to closed-trade accounting.
/// It deliberately supplies no entry rules, fill model, market data, or strategy behavior.
/// </summary>
public sealed class FinancialBacktestRunner
{
    private readonly HistoricalCandleReplay _replay;

    public FinancialBacktestRunner(HistoricalCandleReplay? replay = null) =>
        _replay = replay ?? new HistoricalCandleReplay();

    /// <summary>
    /// Replays candles sequentially and registers the closed simulated trades
    /// returned by <paramref name="onCandle"/> for each candle.
    /// The callback owns all strategy and execution assumptions and must return
    /// only fully closed trades with explicit account-currency PnL and costs.
    /// </summary>
    public async Task<FinancialBacktestResult> RunAsync(
        IAsyncEnumerable<Candle> candles,
        Func<Candle, CancellationToken, ValueTask<IReadOnlyList<SimulatedTrade>>> onCandle,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(candles);
        ArgumentNullException.ThrowIfNull(onCandle);

        var ledger = new SimulatedTradeLedger();
        var candleCount = await _replay.ReplayAsync(
            candles,
            async (candle, token) =>
            {
                var closedTrades = await onCandle(candle, token).ConfigureAwait(false);
                if (closedTrades is null)
                    throw new InvalidDataException("Backtest callback returned a null trade collection.");

                foreach (var trade in closedTrades)
                    ledger.Record(trade);
            },
            cancellationToken).ConfigureAwait(false);

        return new FinancialBacktestResult(candleCount, ledger.CreateReport());
    }
}
