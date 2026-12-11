using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using GoldEngine.Core;

namespace GoldEngine.LiveExecution;

public sealed record DemoExecutionOutcome(bool Sent, string? RejectionReason, DemoOrderResult? Result);

/// <summary>Append-only JSON Lines record of every order decision, sent or not.</summary>
public sealed class DemoOrderJournal(string path)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _path = string.IsNullOrWhiteSpace(path)
        ? throw new ArgumentException("A journal path is required.", nameof(path))
        : path;

    public async Task AppendAsync(DemoJournalEntry entry, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var line = JsonSerializer.Serialize(entry, Options) + "\n";
        await File.AppendAllTextAsync(_path, line, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
    }
}

public sealed record DemoJournalEntry(
    DateTimeOffset Time,
    string Action,
    string Outcome,
    string Symbol,
    TradeSide? Side = null,
    decimal? Volume = null,
    decimal? StopLoss = null,
    decimal? TakeProfit = null,
    string? Rule = null,
    long? Ticket = null,
    string? Reason = null,
    long? Deal = null,
    long? Order = null,
    decimal? Price = null);

/// <summary>
/// Sends a strategy's <see cref="TradeIntent"/> to the demo account after
/// <see cref="DemoOrderGuard"/> approves it with fresh account and risk state, and
/// records every decision in the journal. The kill switch is read before every order.
/// </summary>
public sealed class DemoOrderExecutor
{
    private readonly IDemoTradeTransport _transport;
    private readonly DemoOrderLimits _limits;
    private readonly Func<bool> _killSwitchActive;
    private readonly DemoOrderJournal _journal;
    private readonly TimeProvider _time;

    public DemoOrderExecutor(
        IDemoTradeTransport transport,
        DemoOrderLimits limits,
        Func<bool> killSwitchActive,
        DemoOrderJournal journal,
        TimeProvider? time = null)
    {
        ArgumentNullException.ThrowIfNull(transport);
        ArgumentNullException.ThrowIfNull(limits);
        ArgumentNullException.ThrowIfNull(killSwitchActive);
        ArgumentNullException.ThrowIfNull(journal);
        if (!limits.IsValid)
            throw new ArgumentException("Demo order limits are invalid.", nameof(limits));

        _transport = transport;
        _limits = limits;
        _killSwitchActive = killSwitchActive;
        _journal = journal;
        _time = time ?? TimeProvider.System;
    }

    public async Task<DemoExecutionOutcome> ExecuteAsync(
        TradeIntent intent,
        InstrumentSpecification specification,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(intent);
        ArgumentNullException.ThrowIfNull(specification);

        var account = await _transport.GetAccountAsync(cancellationToken).ConfigureAwait(false);
        var risk = await _transport.GetRiskStateAsync(specification.Symbol, _limits.MagicNumber, cancellationToken)
            .ConfigureAwait(false);
        var reason = DemoOrderGuard.Check(intent, specification, account, risk, _limits, _killSwitchActive());
        var entry = new DemoJournalEntry(_time.GetUtcNow(), "open", "rejected", intent.Symbol, intent.Side,
            intent.Volume, intent.StopPrice, intent.TargetPrice, intent.StrategyRule);

        if (reason is not null)
        {
            await _journal.AppendAsync(entry with { Reason = reason }, cancellationToken).ConfigureAwait(false);
            return new DemoExecutionOutcome(false, reason, null);
        }

        var order = new DemoMarketOrder(intent.Symbol, intent.Side, intent.Volume, intent.StopPrice,
            intent.TargetPrice, _limits.MagicNumber, _limits.DeviationPoints, intent.StrategyRule);
        DemoOrderResult result;
        try
        {
            result = await _transport.SendMarketAsync(order, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            await _journal.AppendAsync(entry with { Outcome = "failed", Reason = exception.Message }, CancellationToken.None)
                .ConfigureAwait(false);
            throw;
        }

        await _journal.AppendAsync(entry with
        {
            Outcome = "sent", Deal = result.Deal, Order = result.Order, Price = result.Price, Volume = result.Volume
        }, cancellationToken).ConfigureAwait(false);
        return new DemoExecutionOutcome(true, null, result);
    }

    /// <summary>
    /// Closes every open position with this engine's magic number on the symbol. It runs
    /// even with the kill switch on (closing only reduces risk), but only on a demo account.
    /// </summary>
    public async Task<IReadOnlyList<DemoOrderResult>> CloseAllAsync(string symbol, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(symbol);
        var account = await _transport.GetAccountAsync(cancellationToken).ConfigureAwait(false);
        if (account.Mode != AccountMode.Demo)
            throw new InvalidOperationException($"Orders are allowed only on a demo account; this is a {account.Mode} account.");

        var positions = await _transport.GetPositionsAsync(symbol, _limits.MagicNumber, cancellationToken).ConfigureAwait(false);
        var results = new List<DemoOrderResult>();
        foreach (var position in positions)
        {
            var result = await _transport.ClosePositionAsync(
                position.Ticket, _limits.MagicNumber, _limits.DeviationPoints, cancellationToken).ConfigureAwait(false);
            results.Add(result);
            await _journal.AppendAsync(new DemoJournalEntry(_time.GetUtcNow(), "close", "sent", position.Symbol,
                position.Side, result.Volume, Ticket: position.Ticket, Deal: result.Deal, Order: result.Order,
                Price: result.Price), cancellationToken).ConfigureAwait(false);
        }

        return results;
    }
}
