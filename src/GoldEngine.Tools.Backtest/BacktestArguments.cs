using System.Globalization;
using GoldEngine.MarketData;

namespace GoldEngine.Tools.Backtest;

public enum BacktestStrategyKind
{
    /// <summary>Never trades: checks that the data runs through the whole pipeline.</summary>
    None,

    /// <summary>Mechanical entries that exercise fills, exits and accounting. Not a trading strategy.</summary>
    PlumbingTest
}

public sealed record BacktestRunOptions(
    string TicksPath,
    string SpecPath,
    string TimeframeName,
    TimeSpan Timeframe,
    BacktestStrategyKind Strategy,
    int StopTicks,
    int TargetTicks,
    decimal SlippageTicks,
    decimal CommissionPerLot,
    bool TickExits,
    string? TradesOutputPath,
    bool Overwrite = false);

public sealed record TickQualityCommandOptions(string TicksPath, string Symbol, TickQualityOptions Thresholds);

/// <summary>Parses the two subcommands. There is no option for credentials, accounts or orders.</summary>
public static class BacktestArguments
{
    public const string Usage = """
        Usage:
          GoldEngine.Tools.Backtest run --ticks <ticks.csv> --spec <spec.json> --strategy <none|plumbing-test>
                 [--timeframe <M1|M5|M15|M30|H1>] [--stop-ticks <n> --target-ticks <n>]
                 [--slippage-ticks <n>] [--commission-per-lot <x>] [--tick-exits] [--trades-out <trades.jsonl> [--overwrite]]
          GoldEngine.Tools.Backtest quality --ticks <ticks.csv> --symbol <name> --max-spread <price>
                 [--gap-seconds <n>] [--list <n>]

          run      Builds Bid candles from the tick file (default M5), quotes each candle with the
                   last tick before its close, and simulates one position at a time with explicit
                   Bid/Ask, slippage and commission. Prints accounting; --trades-out saves closed
                   trades as JSON Lines (an existing file is kept unless --overwrite).
                   --tick-exits checks stop/target on every tick. Entries are labelled with
                   the candle open time but fill at the last tick before the candle close.
                   Strategies: none (never trades) and plumbing-test (enters whenever flat,
                   alternating buy/sell, stop and target in ticks; a pipeline check only, not a
                   trading strategy). Fimathe and Costurada are not available.
          quality  Reports gaps, spreads wider than --max-spread and same-millisecond ticks.
                   Data is never changed.
          Simulation only: no MT5 connection, no orders, no credentials.
        """;

    private const string DefaultTimeframe = "M5";
    private const int DefaultGapSeconds = 60;
    private const int DefaultListedItems = 20;
    private const string OptionPrefix = "--";

    private static readonly HashSet<string> RunValues = new(StringComparer.Ordinal)
    {
        "--ticks", "--spec", "--strategy", "--timeframe", "--stop-ticks", "--target-ticks",
        "--slippage-ticks", "--commission-per-lot", "--trades-out"
    };

    private static readonly HashSet<string> RunFlags = new(StringComparer.Ordinal) { "--tick-exits", "--overwrite" };

    private static readonly HashSet<string> QualityValues = new(StringComparer.Ordinal)
    {
        "--ticks", "--symbol", "--max-spread", "--gap-seconds", "--list"
    };

    public static string? TryParseRun(string[] args, out BacktestRunOptions? options)
    {
        options = null;
        var error = Collect(args, RunValues, RunFlags, out var values, out var flags)
            ?? Require(values, "--ticks", "--spec", "--strategy");
        if (error is not null)
            return error;

        var timeframeName = values.GetValueOrDefault("--timeframe", DefaultTimeframe);
        if (!TickCandleAggregator.TryParseTimeframe(timeframeName, out var timeframe))
            return "--timeframe must be M1, M5, M15, M30 or H1.";

        BacktestStrategyKind strategy;
        switch (values["--strategy"])
        {
            case "none": strategy = BacktestStrategyKind.None; break;
            case "plumbing-test": strategy = BacktestStrategyKind.PlumbingTest; break;
            default: return "--strategy must be none or plumbing-test. Fimathe and Costurada are not available.";
        }

        var stopTicks = 0;
        var targetTicks = 0;
        if (strategy == BacktestStrategyKind.PlumbingTest)
        {
            error = Require(values, "--stop-ticks", "--target-ticks")
                ?? ParsePositiveInt(values["--stop-ticks"], "--stop-ticks", out stopTicks)
                ?? ParsePositiveInt(values["--target-ticks"], "--target-ticks", out targetTicks);
            if (error is not null)
                return error;
        }
        else if (values.ContainsKey("--stop-ticks") || values.ContainsKey("--target-ticks"))
        {
            return "--stop-ticks and --target-ticks apply only to --strategy plumbing-test.";
        }

        error = ParseNonNegative(values, "--slippage-ticks", out var slippage);
        if (error is not null)
            return error;
        error = ParseNonNegative(values, "--commission-per-lot", out var commission);
        if (error is not null)
            return error;

        var tradesOut = values.GetValueOrDefault("--trades-out");
        if (tradesOut is not null)
        {
            error = ValidateOutput(tradesOut, "--trades-out", values["--ticks"], values["--spec"]);
            if (error is not null)
                return error;
        }
        else if (flags.Contains("--overwrite"))
        {
            return "--overwrite applies only with --trades-out.";
        }

        options = new BacktestRunOptions(
            values["--ticks"], values["--spec"], timeframeName, timeframe, strategy,
            stopTicks, targetTicks, slippage, commission,
            flags.Contains("--tick-exits"), tradesOut, flags.Contains("--overwrite"));
        return null;
    }

    public static string? TryParseQuality(string[] args, out TickQualityCommandOptions? options)
    {
        options = null;
        var error = Collect(args, QualityValues, [], out var values, out _)
            ?? Require(values, "--ticks", "--symbol", "--max-spread");
        if (error is not null)
            return error;

        var gapSeconds = DefaultGapSeconds;
        var listed = DefaultListedItems;
        error = ParsePositiveDecimal(values["--max-spread"], "--max-spread", out var maxSpread)
            ?? (values.TryGetValue("--gap-seconds", out var gap) ? ParsePositiveInt(gap, "--gap-seconds", out gapSeconds) : null)
            ?? (values.TryGetValue("--list", out var list) ? ParseNonNegativeInt(list, "--list", out listed) : null);
        if (error is not null)
            return error;

        options = new TickQualityCommandOptions(
            values["--ticks"], values["--symbol"],
            new TickQualityOptions(TimeSpan.FromSeconds(gapSeconds), maxSpread, listed));
        return null;
    }

    private static string? Collect(
        string[] args,
        HashSet<string> valueOptions,
        HashSet<string> flagOptions,
        out Dictionary<string, string> values,
        out HashSet<string> flags)
    {
        values = new Dictionary<string, string>(StringComparer.Ordinal);
        flags = new HashSet<string>(StringComparer.Ordinal);

        for (var i = 0; i < args.Length; i++)
        {
            var name = args[i];
            if (flagOptions.Contains(name))
            {
                if (!flags.Add(name))
                    return $"Option {name} was given more than once.";
                continue;
            }

            if (!valueOptions.Contains(name))
                return $"Unknown option '{name}'.";
            if (values.ContainsKey(name))
                return $"Option {name} was given more than once.";
            if (i + 1 >= args.Length || args[i + 1].StartsWith(OptionPrefix, StringComparison.Ordinal))
                return $"Option {name} requires a value.";

            var value = args[++i];
            if (string.IsNullOrWhiteSpace(value))
                return $"Option {name} requires a non-empty value.";
            values[name] = value;
        }

        return null;
    }

    private static string? ValidateOutput(string output, string name, params string[] inputs)
    {
        try
        {
            var full = Path.GetFullPath(output);
            return inputs.Any(input => string.Equals(Path.GetFullPath(input), full, StringComparison.OrdinalIgnoreCase))
                ? $"{name} must not be one of the input files."
                : null;
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return $"{name} is not a valid file path.";
        }
    }

    private static string? Require(Dictionary<string, string> values, params string[] names)
    {
        var missing = names.Where(name => !values.ContainsKey(name)).ToArray();
        return missing.Length == 0 ? null : $"Missing required option(s): {string.Join(", ", missing)}.";
    }

    private static string? ParsePositiveInt(string raw, string name, out int value) =>
        int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value > 0
            ? null
            : $"{name} must be a positive whole number.";

    private static string? ParseNonNegativeInt(string raw, string name, out int value) =>
        int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out value)
            ? null
            : $"{name} must be a whole number of 0 or more.";

    private static string? ParsePositiveDecimal(string raw, string name, out decimal value) =>
        decimal.TryParse(raw, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value) && value > 0m
            ? null
            : $"{name} must be a positive number (use . as the decimal separator).";

    private static string? ParseNonNegative(Dictionary<string, string> values, string name, out decimal value)
    {
        value = 0m;
        if (!values.TryGetValue(name, out var raw))
            return null;
        return decimal.TryParse(raw, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)
            ? null
            : $"{name} must be a number of 0 or more (use . as the decimal separator).";
    }
}
