using GoldEngine.Accounting;
using GoldEngine.Core;
using GoldEngine.Execution;
using GoldEngine.MarketData;
using GoldEngine.PositionManager;

namespace GoldEngine.Backtesting;

public sealed record HistoricalBacktestOptions(
    decimal SlippageTicks,
    decimal CommissionPerLot)
{
    public bool IsValid => SlippageTicks >= 0m && CommissionPerLot >= 0m;
}

public sealed record HistoricalBacktestResult(
    int CandlesProcessed,
    PositionState? OpenPosition,
    IReadOnlyList<SimulatedTrade> ClosedTrades,
    AccountingReport Accounting);

/// <summary>
/// Single-position historical simulation lifecycle. Entry/exit fills use explicit
/// Bid/Ask snapshots through SimulationExecutor. It never submits broker orders.
/// </summary>
public sealed class HistoricalTradeLifecycle
{
    private readonly HistoricalBacktestRunner _runner;
    private readonly SimulationExecutor _executor;

    public HistoricalTradeLifecycle(
        HistoricalBacktestRunner? runner = null,
        SimulationExecutor? executor = null)
    {
        _runner = runner ?? new HistoricalBacktestRunner();
        _executor = executor ?? new SimulationExecutor();
    }

    public async Task<HistoricalBacktestResult> RunAsync(
        IAsyncEnumerable<Candle> candles,
        InstrumentSpecification specification,
        HistoricalBacktestOptions options,
        Func<Candle, InstrumentSpecification, CancellationToken, ValueTask<HistoricalBacktestEvent>> strategy,
        Func<Candle, CancellationToken, ValueTask<HistoricalQuote?>> quoteProvider,
        Func<DateTimeOffset, string> sessionResolver,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(specification);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(strategy);
        ArgumentNullException.ThrowIfNull(quoteProvider);
        ArgumentNullException.ThrowIfNull(sessionResolver);

        if (!specification.IsValid)
            throw new ArgumentException("A valid broker instrument specification is required.", nameof(specification));
        if (!options.IsValid)
            throw new ArgumentException("Backtest execution options are invalid.", nameof(options));

        var ledger = new SimulatedTradeLedger();
        var closedTrades = new List<SimulatedTrade>();
        OpenSimulatedPosition? open = null;
        var nextTradeNumber = 0;

        var processed = await _runner.RunAsync(
            candles,
            specification,
            strategy,
            quoteProvider,
            (backtestEvent, quote, spec, token) =>
            {
                token.ThrowIfCancellationRequested();

                if (open is not null)
                {
                    var exit = PositionRules.EvaluateQuoteExit(
                        open.Position, quote.Bid, quote.Ask, quote.Time);

                    if (exit is not null)
                    {
                        var closingSide = open.Position.Side == TradeSide.Buy
                            ? TradeSide.Sell
                            : TradeSide.Buy;
                        var closeIntent = new TradeIntent(
                            spec.Symbol,
                            closingSide,
                            exit.FillPrice,
                            open.Position.StopPrice,
                            null,
                            open.Position.Volume,
                            quote.Time,
                            "HISTORICAL_POSITION_EXIT",
                            exit.Reason.ToString());

                        var exitFill = _executor.Fill(
                            closeIntent, spec, quote.Bid, quote.Ask,
                            options.SlippageTicks, options.CommissionPerLot,
                            quote.Time, ExecutionMode.Backtest);

                        var direction = open.Position.Side == TradeSide.Buy ? 1m : -1m;
                        var pnlTicks = (exitFill.FillPrice - open.EntryFill.FillPrice) /
                                       spec.TickSize * direction;
                        var grossPnl = pnlTicks * spec.TickValue * open.Position.Volume;

                        var trade = new SimulatedTrade(
                            $"historical-{++nextTradeNumber:D6}",
                            spec.Symbol,
                            open.Position.Side,
                            open.Position.OpenedAt,
                            quote.Time,
                            open.EntryFill.FillPrice,
                            exitFill.FillPrice,
                            grossPnl,
                            SpreadCost: 0m,
                            CommissionCost: open.EntryFill.Commission + exitFill.Commission,
                            SlippageCost: 0m,
                            Session: open.Session,
                            ExitReason: exit.Reason.ToString());

                        ledger.Record(trade);
                        closedTrades.Add(trade);
                        open = null;
                    }
                }

                if (backtestEvent.Intent is not null)
                {
                    if (backtestEvent.Status != DecisionStatus.Approved)
                        throw new InvalidDataException("A trade intent requires an Approved event.");
                    if (open is not null)
                        throw new InvalidOperationException("Pyramiding and multiple simultaneous positions are not supported.");

                    ValidateIntent(backtestEvent.Intent, spec, quote);

                    var entryFill = _executor.Fill(
                        backtestEvent.Intent, spec, quote.Bid, quote.Ask,
                        options.SlippageTicks, options.CommissionPerLot,
                        quote.Time, ExecutionMode.Backtest);

                    var session = sessionResolver(quote.Time);
                    if (string.IsNullOrWhiteSpace(session))
                        throw new InvalidDataException("Session resolver must return an explicit session label.");

                    open = new OpenSimulatedPosition(
                        new PositionState(
                            spec.Symbol,
                            backtestEvent.Intent.Side,
                            entryFill.FillPrice,
                            backtestEvent.Intent.StopPrice,
                            backtestEvent.Intent.Volume,
                            quote.Time,
                            IsOpen: true,
                            backtestEvent.Intent.TargetPrice),
                        entryFill,
                        session);
                }

                return ValueTask.CompletedTask;
            },
            cancellationToken).ConfigureAwait(false);

        return new HistoricalBacktestResult(
            processed,
            open?.Position,
            closedTrades.AsReadOnly(),
            ledger.CreateReport());
    }

    private static void ValidateIntent(TradeIntent intent, InstrumentSpecification specification, HistoricalQuote quote)
    {
        if (!string.Equals(intent.Symbol, specification.Symbol, StringComparison.Ordinal))
            throw new InvalidDataException("Intent symbol does not match the instrument specification.");
        if (!Enum.IsDefined(intent.Side))
            throw new InvalidDataException("Intent side is invalid.");
        if (intent.Volume < specification.MinimumVolume ||
            intent.Volume % specification.VolumeStep != 0m ||
            (specification.MaximumVolume is { } maximum && intent.Volume > maximum))
            throw new InvalidDataException("Intent volume violates broker minimum, step, or maximum.");
        if (intent.EntryPrice % specification.TickSize != 0m ||
            intent.StopPrice % specification.TickSize != 0m ||
            (intent.TargetPrice is { } target && target % specification.TickSize != 0m))
            throw new InvalidDataException("Intent prices must align to the broker tick size.");

        var validStop = intent.Side == TradeSide.Buy
            ? intent.StopPrice < intent.EntryPrice
            : intent.StopPrice > intent.EntryPrice;
        if (!validStop)
            throw new InvalidDataException("Intent stop must be on the losing side of the requested entry.");
        if (specification.StopsLevelDistance is { } minimumDistance &&
            Math.Abs(intent.EntryPrice - intent.StopPrice) < minimumDistance)
            throw new InvalidDataException("Intent stop is inside the broker stops level.");

        var executableExitQuote = intent.Side == TradeSide.Buy ? quote.Bid : quote.Ask;
        var stopAlreadyTouched = intent.Side == TradeSide.Buy
            ? executableExitQuote <= intent.StopPrice
            : executableExitQuote >= intent.StopPrice;
        if (stopAlreadyTouched)
            throw new InvalidDataException("The executable quote has already reached the proposed stop.");

        if (intent.TargetPrice is { } targetPrice)
        {
            var validTarget = intent.Side == TradeSide.Buy
                ? targetPrice > intent.EntryPrice
                : targetPrice < intent.EntryPrice;
            if (!validTarget)
                throw new InvalidDataException("Intent target must be on the profitable side of the requested entry.");

            var targetAlreadyTouched = intent.Side == TradeSide.Buy
                ? executableExitQuote >= targetPrice
                : executableExitQuote <= targetPrice;
            if (targetAlreadyTouched)
                throw new InvalidDataException("The executable quote has already reached the proposed target.");
        }
    }

    private sealed record OpenSimulatedPosition(
        PositionState Position,
        SimulatedFill EntryFill,
        string Session);
}
