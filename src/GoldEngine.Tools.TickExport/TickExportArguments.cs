using System.Globalization;
using System.Text.RegularExpressions;

namespace GoldEngine.Tools.TickExport;

/// <summary>Validated command-line settings. There is deliberately no credential option.</summary>
public sealed record TickExportOptions(
    string Symbol,
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtc,
    string OutputPath,
    string PythonExecutable,
    string WorkerScriptPath,
    string? TerminalPath,
    int TickChunkMinutes,
    bool Overwrite);

public static partial class TickExportArguments
{
    public const string Usage = """
        Usage: GoldEngine.Tools.TickExport --symbol <name> --from <utc> --to <utc> --out <file.csv>
                 [--python <exe>] [--worker <mt5_readonly_worker.py>] [--terminal <terminal64.exe>]
                 [--chunk-minutes <n>] [--overwrite]

          Downloads recorded Bid/Ask ticks in [from, to) from an MT5 terminal that is
          already running and logged in, and writes them as time,bid,ask CSV.
          Times need an explicit offset, e.g. 2026-01-05T00:00:00Z.
          Read-only: no orders, no credentials.
        """;

    private const string DefaultPython = "python";
    private const int DefaultChunkMinutes = 60;
    private static readonly string DefaultWorker = Path.Combine("tools", "mt5-readonly", "mt5_readonly_worker.py");

    private static readonly HashSet<string> ValueOptions = new(StringComparer.Ordinal)
    {
        "--symbol", "--from", "--to", "--out", "--python", "--worker", "--terminal", "--chunk-minutes"
    };

    private const string OverwriteFlag = "--overwrite";

    public static bool TryParse(string[] args, out TickExportOptions? options, out string? error)
    {
        ArgumentNullException.ThrowIfNull(args);
        options = null;

        error = Collect(args, out var values, out var overwrite)
            ?? Require(values, "--symbol", "--from", "--to", "--out");
        if (error is not null)
            return false;

        var fromError = ParseUtc(values["--from"], "--from", out var fromUtc);
        var toError = ParseUtc(values["--to"], "--to", out var toUtc);
        var chunkError = ParseChunkMinutes(values, out var chunkMinutes);
        error = fromError
            ?? toError
            ?? (fromUtc < toUtc ? null : "--from must be earlier than --to.")
            ?? chunkError;
        if (error is not null)
            return false;

        options = new TickExportOptions(
            values["--symbol"],
            fromUtc,
            toUtc,
            values["--out"],
            values.GetValueOrDefault("--python", DefaultPython),
            values.GetValueOrDefault("--worker", DefaultWorker),
            values.GetValueOrDefault("--terminal"),
            chunkMinutes,
            overwrite);
        return true;
    }

    private static string? Collect(string[] args, out Dictionary<string, string> values, out bool overwrite)
    {
        values = new Dictionary<string, string>(StringComparer.Ordinal);
        overwrite = false;

        for (var i = 0; i < args.Length; i++)
        {
            var name = args[i];
            if (name == OverwriteFlag)
            {
                if (overwrite)
                    return $"Option {name} was given more than once.";
                overwrite = true;
                continue;
            }

            if (!ValueOptions.Contains(name))
                return $"Unknown option '{name}'.";
            if (values.ContainsKey(name))
                return $"Option {name} was given more than once.";
            if (i + 1 >= args.Length)
                return $"Option {name} requires a value.";

            var value = args[++i];
            if (string.IsNullOrWhiteSpace(value))
                return $"Option {name} requires a non-empty value.";
            values[name] = value;
        }

        return null;
    }

    private static string? Require(Dictionary<string, string> values, params string[] names)
    {
        var missing = names.Where(name => !values.ContainsKey(name)).ToArray();
        return missing.Length == 0 ? null : $"Missing required option(s): {string.Join(", ", missing)}.";
    }

    private static string? ParseUtc(string value, string name, out DateTimeOffset utc)
    {
        utc = default;
        if (!ExplicitOffset().IsMatch(value) ||
            !DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            return $"{name} must be an ISO-8601 time with an explicit offset, e.g. 2026-01-05T00:00:00Z.";

        utc = parsed.ToUniversalTime();
        return null;
    }

    private static string? ParseChunkMinutes(Dictionary<string, string> values, out int chunkMinutes)
    {
        chunkMinutes = DefaultChunkMinutes;
        if (!values.TryGetValue("--chunk-minutes", out var raw))
            return null;

        return int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out chunkMinutes) && chunkMinutes > 0
            ? null
            : "--chunk-minutes must be a positive whole number.";
    }

    [GeneratedRegex(@"(Z|[+-]\d{2}:\d{2})$", RegexOptions.CultureInvariant)]
    private static partial Regex ExplicitOffset();
}
