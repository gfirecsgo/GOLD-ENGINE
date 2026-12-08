using GoldEngine.Core;
using GoldEngine.MT5;

namespace GoldEngine.Tests;

public sealed class Mt5PythonProcessTransportTests
{
    [Fact]
    public async Task ProcessBridgeReadsMetadataAndOnlyCompletedCandles()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"gold-engine-mt5-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        var worker = Path.Combine(folder, "fake_worker.py");
        await File.WriteAllTextAsync(worker, """
            import json
            import sys

            def emit(value):
                print(json.dumps(value), flush=True)

            for line in sys.stdin:
                request = json.loads(line)
                op = request.get("op")
                if op == "initialize":
                    emit({"type": "ready"})
                elif op == "symbol_info":
                    emit({
                        "type": "instrument", "symbol": "TEST.SYM",
                        "contractSize": 100, "tickSize": 0.01, "tickValue": 1,
                        "minimumVolume": 0.01, "volumeStep": 0.01, "maximumVolume": 10,
                        "stopsLevelPoints": 0, "point": 0.01,
                        "accountCurrency": "USD", "tickValueLoss": 1
                    })
                elif op == "subscribe_candles":
                    emit({"type": "subscribed", "symbol": "TEST.SYM", "timeframe": "M1"})
                    emit({"type": "candle", "time": "2026-01-05T10:00:00Z",
                          "open": 100, "high": 101, "low": 99, "close": 100.5, "volume": 2})
                    emit({"type": "candle", "time": "2026-01-05T10:01:00Z",
                          "open": 100.5, "high": 102, "low": 100, "close": 101, "volume": 3})
                    for next_line in sys.stdin:
                        if json.loads(next_line).get("op") == "unsubscribe":
                            emit({"type": "unsubscribed"})
                            break
            """);

        try
        {
            await using var transport = new Mt5PythonProcessTransport(
                new Mt5PythonTransportOptions("python", worker));

            await transport.ConnectAsync(CancellationToken.None);
            var spec = await transport.GetInstrumentSpecificationAsync("TEST.SYM", CancellationToken.None);
            Assert.True(spec.IsValid);
            Assert.Equal(100m, spec.ContractSize);
            Assert.Equal("USD", spec.AccountCurrency);

            var candles = new List<Candle>();
            await foreach (var candle in transport.SubscribeCandlesAsync("TEST.SYM", "M1", CancellationToken.None))
            {
                candles.Add(candle);
                if (candles.Count == 2)
                    break;
            }

            Assert.Equal(2, candles.Count);
            Assert.Equal(DateTimeOffset.Parse("2026-01-05T10:00:00Z"), candles[0].Time);
            Assert.Equal(DateTimeOffset.Parse("2026-01-05T10:01:00Z"), candles[1].Time);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Theory]
    [InlineData(99)]
    [InlineData(60_001)]
    public void InvalidPollIntervalsAreRejected(int pollIntervalMilliseconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Mt5PythonProcessTransport(
                new Mt5PythonTransportOptions("python", "worker.py", PollIntervalMilliseconds: pollIntervalMilliseconds)));
    }
}
