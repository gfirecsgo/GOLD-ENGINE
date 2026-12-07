using GoldEngine.Core;

namespace GoldEngine.MT5;

/// <summary>
/// Read-only boundary for a future MT5/StockSharp market-data connector.
/// Intentionally exposes no order placement, modification, or cancellation API.
/// </summary>
public interface IReadOnlyMt5Adapter : IAsyncDisposable
{
    Task ConnectAsync(CancellationToken cancellationToken);
    Task<InstrumentSpecification> GetInstrumentSpecificationAsync(
        string symbol,
        CancellationToken cancellationToken);
    IAsyncEnumerable<Candle> SubscribeCandlesAsync(
        string symbol,
        string timeframe,
        CancellationToken cancellationToken);
}
