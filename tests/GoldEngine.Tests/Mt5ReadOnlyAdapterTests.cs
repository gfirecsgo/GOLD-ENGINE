using System.Runtime.CompilerServices;
using GoldEngine.Core;
using GoldEngine.MT5;

namespace GoldEngine.Tests;

public sealed class Mt5ReadOnlyAdapterTests
{
    [Fact]
    public async Task ConnectIsIdempotentAndExposesConnectionState()
    {
        var transport = new FakeMarketDataTransport();
        await using var adapter = new Mt5ReadOnlyAdapter(transport);

        Assert.False(adapter.IsConnected);

        await adapter.ConnectAsync(CancellationToken.None);
        await adapter.ConnectAsync(CancellationToken.None);

        Assert.True(adapter.IsConnected);
        Assert.Equal(1, transport.ConnectCalls);
    }

    [Fact]
    public async Task SpecificationCannotBeReadBeforeConnection()
    {
        await using var adapter = new Mt5ReadOnlyAdapter(new FakeMarketDataTransport());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            adapter.GetInstrumentSpecificationAsync("TEST.SYM", CancellationToken.None));
    }

    [Fact]
    public async Task BrokerSpecificationIsReturnedOnlyWhenValidAndForRequestedSymbol()
    {
        var transport = new FakeMarketDataTransport();
        await using var adapter = new Mt5ReadOnlyAdapter(transport);
        await adapter.ConnectAsync(CancellationToken.None);

        var specification = await adapter.GetInstrumentSpecificationAsync(
            "TEST.SYM", CancellationToken.None);

        Assert.Equal("TEST.SYM", specification.Symbol);
        Assert.True(specification.IsValid);
    }

    [Fact]
    public async Task InvalidBrokerSpecificationFailsClosed()
    {
        var transport = new FakeMarketDataTransport
        {
            Specification = new InstrumentSpecification(
                "TEST.SYM", 0m, 0.01m, 1m, 0.01m, 0.01m, AccountCurrency: "ACC")
        };
        await using var adapter = new Mt5ReadOnlyAdapter(transport);
        await adapter.ConnectAsync(CancellationToken.None);

        await Assert.ThrowsAsync<InvalidDataException>(() =>
            adapter.GetInstrumentSpecificationAsync("TEST.SYM", CancellationToken.None));
    }

    [Fact]
    public async Task SpecificationForAnotherSymbolFailsClosed()
    {
        var transport = new FakeMarketDataTransport
        {
            Specification = new InstrumentSpecification(
                "OTHER.SYM", 100m, 0.01m, 1m, 0.01m, 0.01m, AccountCurrency: "ACC")
        };
        await using var adapter = new Mt5ReadOnlyAdapter(transport);
        await adapter.ConnectAsync(CancellationToken.None);

        await Assert.ThrowsAsync<InvalidDataException>(() =>
            adapter.GetInstrumentSpecificationAsync("TEST.SYM", CancellationToken.None));
    }

    [Fact]
    public async Task CandleSubscriptionPassesThroughValidChronologicalCandles()
    {
        var expected = new[]
        {
            new Candle(TestData.T0, 100m, 101m, 99m, 100.5m, 1m),
            new Candle(TestData.T0.AddMinutes(1), 100.5m, 102m, 100m, 101m, 2m)
        };
        var transport = new FakeMarketDataTransport { Candles = expected };
        await using var adapter = new Mt5ReadOnlyAdapter(transport);
        await adapter.ConnectAsync(CancellationToken.None);

        var actual = new List<Candle>();
        await foreach (var candle in adapter.SubscribeCandlesAsync(
            "TEST.SYM", "M1", CancellationToken.None))
        {
            actual.Add(candle);
        }

        Assert.Equal(expected, actual);
    }

    [Fact]
    public async Task InvalidCandleFailsClosed()
    {
        var transport = new FakeMarketDataTransport
        {
            Candles = [new Candle(TestData.T0, 100m, 99m, 101m, 100m, 1m)]
        };
        await using var adapter = new Mt5ReadOnlyAdapter(transport);
        await adapter.ConnectAsync(CancellationToken.None);

        await Assert.ThrowsAsync<InvalidDataException>(async () =>
        {
            await foreach (var _ in adapter.SubscribeCandlesAsync(
                "TEST.SYM", "M1", CancellationToken.None))
            {
            }
        });
    }

    [Fact]
    public async Task OutOfOrderCandlesFailClosed()
    {
        var transport = new FakeMarketDataTransport
        {
            Candles =
            [
                new Candle(TestData.T0.AddMinutes(1), 100m, 101m, 99m, 100.5m, 1m),
                new Candle(TestData.T0, 100m, 101m, 99m, 100.5m, 1m)
            ]
        };
        await using var adapter = new Mt5ReadOnlyAdapter(transport);
        await adapter.ConnectAsync(CancellationToken.None);

        await Assert.ThrowsAsync<InvalidDataException>(async () =>
        {
            await foreach (var _ in adapter.SubscribeCandlesAsync(
                "TEST.SYM", "M1", CancellationToken.None))
            {
            }
        });
    }

    [Fact]
    public async Task DisposedAdapterRejectsFurtherUse()
    {
        var adapter = new Mt5ReadOnlyAdapter(new FakeMarketDataTransport());
        await adapter.DisposeAsync();

        await Assert.ThrowsAsync<ObjectDisposedException>(() =>
            adapter.ConnectAsync(CancellationToken.None));
    }

    private sealed class FakeMarketDataTransport : IReadOnlyMt5MarketDataTransport
    {
        public int ConnectCalls { get; private set; }

        public InstrumentSpecification Specification { get; init; } =
            new("TEST.SYM", 100m, 0.01m, 1m, 0.01m, 0.01m, AccountCurrency: "ACC");

        public IReadOnlyList<Candle> Candles { get; init; } =
        [
            new Candle(TestData.T0, 100m, 101m, 99m, 100.5m, 1m)
        ];

        public Task ConnectAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ConnectCalls++;
            return Task.CompletedTask;
        }

        public Task<InstrumentSpecification> GetInstrumentSpecificationAsync(
            string symbol,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(Specification);
        }

        public async IAsyncEnumerable<Candle> SubscribeCandlesAsync(
            string symbol,
            string timeframe,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            foreach (var candle in Candles)
            {
                cancellationToken.ThrowIfCancellationRequested();
                yield return candle;
                await Task.Yield();
            }
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
