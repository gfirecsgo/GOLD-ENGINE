using GoldEngine.Accounting;
using GoldEngine.Core;

namespace GoldEngine.Tests;

public sealed class FinancialAccountingTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static SimulatedTrade Trade(
        string id,
        int exitMinute,
        decimal gross,
        decimal spread = 0m,
        decimal commission = 0m,
        decimal slippage = 0m,
        decimal swap = 0m,
        decimal fees = 0m,
        string session = "session-a") =>
        new(id, "TEST", "USD", TradeSide.Buy, 0.01m, T0, T0.AddMinutes(exitMinute), 100m, 101m,
            gross, spread, commission, slippage, session, "manual", swap, fees);

    [Fact]
    public void NetPnlIncludesEveryExplicitCostAndDuration()
    {
        var trade = Trade("t1", 90, 12m, 1m, 2m, 1.5m, 0.5m, 1m);

        Assert.Equal(6m, trade.NetPnl);
        Assert.Equal(TimeSpan.FromMinutes(90), trade.Duration);
    }

    [Fact]
    public void LedgerRegistersClosedTradesAndRejectsDuplicateIds()
    {
        var ledger = new SimulatedTradeLedger();
        var trade = Trade("t1", 1, 2m);

        ledger.Record(trade);

        Assert.Equal(1, ledger.Count);
        Assert.Equal(trade, Assert.Single(ledger.CreateReport().Trades));
        Assert.Throws<ArgumentException>(() => ledger.Record(trade));
    }

    [Fact]
    public void ReportSortsChronologicallyAndCalculatesAggregateMetrics()
    {
        var report = AccountingReportBuilder.Build(new[]
        {
            Trade("loss-2", 3, -5m, session: "Asia"),
            Trade("win", 2, 10m, spread: 1m, session: "Europe"),
            Trade("loss-1", 1, -3m, session: "Asia"),
            Trade("flat", 4, 0m, session: "Asia")
        });

        Assert.Equal(new[] { "loss-1", "win", "loss-2", "flat" }, report.Trades.Select(t => t.TradeId));
        Assert.Equal(4, report.Overall.TradeCount);
        Assert.Equal("USD", report.Overall.AccountCurrency);
        Assert.Equal(1m, report.Overall.NetPnl);
        Assert.Equal(9m / 8m, report.Overall.ProfitFactor);
        Assert.Equal(5m, report.Overall.MaximumDrawdown);
        Assert.Equal(5m / 6m * 100m, report.Overall.MaximumDrawdownPercent);
        Assert.Equal(25m, report.Overall.WinRate);
        Assert.Equal(0.25m, report.Overall.Expectancy);
        Assert.Equal(1, report.Overall.MaximumConsecutiveLosses);
        Assert.Equal(new[] { "Asia", "Europe" }, report.Sessions.Select(s => s.Session));
        Assert.Equal(2, report.Sessions[0].Metrics.MaximumConsecutiveLosses);
    }

    [Fact]
    public void ProfitFactorIsNullWithoutTradesOrLossesAndZeroWhenOnlyLosses()
    {
        var empty = AccountingReportBuilder.Build(Array.Empty<SimulatedTrade>()).Overall;
        Assert.Null(empty.ProfitFactor);
        Assert.Null(empty.AccountCurrency);
        Assert.Null(empty.WinRate);
        Assert.Null(empty.Expectancy);
        Assert.Null(empty.MaximumDrawdownPercent);

        var noLosses = AccountingReportBuilder.Build(new[] { Trade("win", 1, 2m) }).Overall;
        Assert.Null(noLosses.ProfitFactor);

        var onlyLosses = AccountingReportBuilder.Build(new[] { Trade("loss", 1, -2m) }).Overall;
        Assert.Equal(0m, onlyLosses.ProfitFactor);
        Assert.Equal(0m, onlyLosses.WinRate);
        Assert.Equal(2m, onlyLosses.MaximumDrawdown);
        Assert.Null(onlyLosses.MaximumDrawdownPercent);
    }

    [Fact]
    public void EqualExitTimesUseTradeIdAsDeterministicTieBreaker()
    {
        var report = AccountingReportBuilder.Build(new[]
        {
            Trade("z", 1, 1m), Trade("a", 1, -1m)
        });

        Assert.Equal(new[] { "a", "z" }, report.Trades.Select(t => t.TradeId));
    }

    [Fact]
    public void InvalidTradeAndDuplicateIdsAreRejected()
    {
        Assert.Throws<ArgumentException>(() => Trade("bad", -1, 1m).Validate());
        Assert.Throws<ArgumentException>(() => AccountingReportBuilder.Build(new[]
        {
            Trade("same", 1, 1m), Trade("same", 2, 1m)
        }));
        Assert.Throws<ArgumentOutOfRangeException>(() => Trade("cost", 1, 1m, spread: -1m).Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() => (Trade("volume", 1, 1m) with { Volume = 0m }).Validate());
    }

    [Fact]
    public void ReportRejectsMixedAccountCurrenciesWithoutFxConversion()
    {
        var usd = Trade("usd", 1, 10m);
        var eur = Trade("eur", 2, 10m) with { AccountCurrency = "EUR" };

        Assert.Throws<ArgumentException>(() => AccountingReportBuilder.Build([usd, eur]));
    }

    [Fact]
    public void JsonlRoundTripsTradesAndRejectsMalformedOrInvalidRecords()
    {
        var path = Path.Combine(Path.GetTempPath(), $"accounting-{Guid.NewGuid():N}.jsonl");
        try
        {
            var trades = new[] { Trade("one", 1, 4.25m, commission: 0.25m), Trade("two", 2, -2m) };
            JsonlTradeStore.WriteAll(path, trades);
            Assert.Equal(trades, JsonlTradeStore.ReadAll(path));

            File.WriteAllText(path, "{malformed}\n");
            var error = Assert.Throws<FormatException>(() => JsonlTradeStore.ReadAll(path));
            Assert.Contains("line 1", error.Message, StringComparison.OrdinalIgnoreCase);

            File.WriteAllText(path, "{\"TradeId\":\"x\",\"Symbol\":\"TEST\"}\n");
            Assert.Throws<FormatException>(() => JsonlTradeStore.ReadAll(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void JsonlAppendAddsSeparateLinesAndLeavesFileUnchangedForInvalidTrade()
    {
        var path = Path.Combine(Path.GetTempPath(), $"accounting-append-{Guid.NewGuid():N}.jsonl");
        try
        {
            var first = Trade("first", 1, 2m);
            var second = Trade("second", 2, -1m);
            File.WriteAllText(path, JsonlTradeStore.SerializeLine(first));

            JsonlTradeStore.Append(path, second);

            Assert.Equal(new[] { first, second }, JsonlTradeStore.ReadAll(path));
            var before = File.ReadAllBytes(path);
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                JsonlTradeStore.Append(path, Trade("invalid", 3, 1m) with { Volume = 0m }));
            Assert.Equal(before, File.ReadAllBytes(path));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
