namespace GoldEngine.Core;

public enum TradeSide { Buy, Sell }
public enum DecisionStatus { NoTrade, Candidate, Rejected, Approved }
public enum ExecutionMode { Research, Backtest, Paper }

public sealed record Candle(
    DateTimeOffset Time,
    decimal Open,
    decimal High,
    decimal Low,
    decimal Close,
    decimal Volume)
{
    public bool IsValid =>
        High >= Low &&
        High >= Open && High >= Close &&
        Low <= Open && Low <= Close &&
        Volume >= 0;
}

public sealed record InstrumentSpecification(
    string Symbol,
    decimal ContractSize,
    decimal TickSize,
    decimal TickValue,
    decimal MinimumVolume,
    decimal VolumeStep,
    decimal? StopsLevelPoints = null,
    string AccountCurrency = "EUR")
{
    public bool IsValid =>
        !string.IsNullOrWhiteSpace(Symbol) &&
        ContractSize > 0 && TickSize > 0 && TickValue > 0 &&
        MinimumVolume > 0 && VolumeStep > 0;
}

public sealed record TradeIntent(
    string Symbol,
    TradeSide Side,
    decimal EntryPrice,
    decimal StopPrice,
    decimal? TargetPrice,
    decimal Volume,
    DateTimeOffset CreatedAt,
    string StrategyRule,
    string Explanation);

public sealed record Decision(
    DecisionStatus Status,
    string ReasonCode,
    string Explanation,
    TradeIntent? Intent = null);
