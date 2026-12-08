using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using GoldEngine.Core;
using GoldEngine.MarketData;

namespace GoldEngine.MT5;

/// <summary>
/// Read-only bridge to the official MetaTrader5 Python package. It launches a
/// local worker process and exposes only symbol metadata and completed candles.
/// </summary>
public sealed class Mt5PythonProcessTransport : IReadOnlyMt5MarketDataTransport
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly Mt5PythonTransportOptions _options;
    private readonly SemaphoreSlim _ioLock = new(1, 1);
    private Process? _process;
    private StreamWriter? _input;
    private StreamReader? _output;
    private int _subscriptionActive;
    private int _disposed;

    public Mt5PythonProcessTransport(Mt5PythonTransportOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.PythonExecutable))
            throw new ArgumentException("Python executable is required.", nameof(options));
        if (string.IsNullOrWhiteSpace(options.WorkerScriptPath))
            throw new ArgumentException("Worker script path is required.", nameof(options));
        if (options.PollIntervalMilliseconds is < 100 or > 60_000)
            throw new ArgumentOutOfRangeException(nameof(options), "Poll interval must be between 100 and 60000 ms.");
        _options = options;
    }

    public async Task ConnectAsync(CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        await _ioLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfDisposed();
            if (_process is { HasExited: false })
                return;

            await StopProcessAsync().ConfigureAwait(false);
            var start = new ProcessStartInfo
            {
                FileName = _options.PythonExecutable,
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            start.ArgumentList.Add(_options.WorkerScriptPath);
            start.ArgumentList.Add("--poll-ms");
            start.ArgumentList.Add(_options.PollIntervalMilliseconds.ToString(CultureInfo.InvariantCulture));
            if (!string.IsNullOrWhiteSpace(_options.TerminalPath))
            {
                start.ArgumentList.Add("--terminal-path");
                start.ArgumentList.Add(_options.TerminalPath);
            }

            var process = new Process { StartInfo = start, EnableRaisingEvents = true };
            if (!process.Start())
                throw new InvalidOperationException("Could not start the MT5 Python worker.");

            _process = process;
            _input = process.StandardInput;
            _output = process.StandardOutput;
            _ = process.StandardError.ReadToEndAsync();

            try
            {
                await SendAsync(new { op = "initialize" }, cancellationToken).ConfigureAwait(false);
                using var response = await ReadJsonAsync(cancellationToken).ConfigureAwait(false);
                EnsureResponse(response.RootElement, "ready");
            }
            catch
            {
                await StopProcessAsync().ConfigureAwait(false);
                throw;
            }
        }
        finally
        {
            _ioLock.Release();
        }
    }

    public async Task<InstrumentSpecification> GetInstrumentSpecificationAsync(
        string symbol,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(symbol);
        EnsureConnected();
        if (Volatile.Read(ref _subscriptionActive) != 0)
            throw new InvalidOperationException("Stop the candle subscription before requesting symbol metadata.");

        await _ioLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await SendAsync(new { op = "symbol_info", symbol }, cancellationToken).ConfigureAwait(false);
            using var response = await ReadJsonAsync(cancellationToken).ConfigureAwait(false);
            var root = response.RootElement;
            EnsureResponse(root, "instrument");

            var specification = new InstrumentSpecification(
                Symbol: RequiredString(root, "symbol"),
                ContractSize: RequiredDecimal(root, "contractSize"),
                TickSize: RequiredDecimal(root, "tickSize"),
                TickValue: RequiredDecimal(root, "tickValue"),
                MinimumVolume: RequiredDecimal(root, "minimumVolume"),
                VolumeStep: RequiredDecimal(root, "volumeStep"),
                StopsLevelPoints: OptionalDecimal(root, "stopsLevelPoints"),
                AccountCurrency: RequiredString(root, "accountCurrency"),
                TickValueLoss: OptionalDecimal(root, "tickValueLoss"),
                MaximumVolume: OptionalDecimal(root, "maximumVolume"),
                Point: OptionalDecimal(root, "point"));

            if (!specification.IsValid)
                throw new InvalidDataException("MT5 returned incomplete or invalid symbol metadata.");
            if (!string.Equals(specification.Symbol, symbol, StringComparison.Ordinal))
                throw new InvalidDataException("MT5 returned metadata for a different symbol.");
            return specification;
        }
        finally
        {
            _ioLock.Release();
        }
    }

    public async IAsyncEnumerable<Candle> SubscribeCandlesAsync(
        string symbol,
        string timeframe,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(symbol);
        ArgumentException.ThrowIfNullOrWhiteSpace(timeframe);
        EnsureConnected();
        if (Interlocked.CompareExchange(ref _subscriptionActive, 1, 0) != 0)
            throw new InvalidOperationException("Only one MT5 candle subscription may be active.");

        var workerSubscriptionEnded = false;
        try
        {
            await _ioLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                EnsureConnected();
                await SendAsync(new { op = "subscribe_candles", symbol, timeframe }, cancellationToken)
                    .ConfigureAwait(false);
                using var acknowledgement = await ReadJsonAsync(cancellationToken).ConfigureAwait(false);
                EnsureResponse(acknowledgement.RootElement, "subscribed");
            }
            finally
            {
                _ioLock.Release();
            }

            DateTimeOffset? previousTime = null;
            while (true)
            {
                using var response = await ReadJsonAsync(cancellationToken).ConfigureAwait(false);
                var root = response.RootElement;
                var type = RequiredString(root, "type");
                if (type == "error")
                {
                    workerSubscriptionEnded = true;
                    throw new InvalidDataException(OptionalString(root, "message") ?? "MT5 worker reported an error.");
                }
                if (type == "unsubscribed")
                {
                    workerSubscriptionEnded = true;
                    yield break;
                }
                if (type != "candle")
                    throw new InvalidDataException($"Unexpected MT5 worker message type '{type}'.");

                var candle = new Candle(
                    RequiredTimestamp(root, "time"),
                    RequiredDecimal(root, "open"),
                    RequiredDecimal(root, "high"),
                    RequiredDecimal(root, "low"),
                    RequiredDecimal(root, "close"),
                    RequiredDecimal(root, "volume"));

                if (!CandleValidation.IsUsable(candle))
                    throw new InvalidDataException("MT5 worker emitted an invalid candle.");
                if (previousTime is { } previous && candle.Time <= previous)
                    continue;

                previousTime = candle.Time;
                yield return candle;
            }
        }
        finally
        {
            if (!workerSubscriptionEnded && _process is { HasExited: false })
            {
                try
                {
                    await _ioLock.WaitAsync(CancellationToken.None).ConfigureAwait(false);
                    try
                    {
                        await SendAsync(new { op = "unsubscribe" }, CancellationToken.None).ConfigureAwait(false);
                    }
                    finally
                    {
                        _ioLock.Release();
                    }

                    using var acknowledgement = await ReadJsonAsync(CancellationToken.None)
                        .WaitAsync(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
                    EnsureResponse(acknowledgement.RootElement, "unsubscribed");
                }
                catch (Exception exception) when (exception is TimeoutException or EndOfStreamException or InvalidDataException or InvalidOperationException)
                {
                    await StopProcessAsync().ConfigureAwait(false);
                }
            }

            Interlocked.Exchange(ref _subscriptionActive, 0);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        await _ioLock.WaitAsync().ConfigureAwait(false);
        try
        {
            await StopProcessAsync().ConfigureAwait(false);
        }
        finally
        {
            _ioLock.Release();
            _ioLock.Dispose();
        }
    }

    private async Task SendAsync(object request, CancellationToken cancellationToken)
    {
        EnsureConnected();
        var input = _input ?? throw new InvalidOperationException("MT5 worker input is unavailable.");
        var line = JsonSerializer.Serialize(request, JsonOptions);
        await input.WriteLineAsync(line.AsMemory(), cancellationToken).ConfigureAwait(false);
        await input.FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task<JsonDocument> ReadJsonAsync(CancellationToken cancellationToken)
    {
        var output = _output ?? throw new InvalidOperationException("MT5 worker output is unavailable.");
        var line = await output.ReadLineAsync(cancellationToken).ConfigureAwait(false);
        if (line is null)
        {
            var code = _process is { HasExited: true } process
                ? process.ExitCode.ToString(CultureInfo.InvariantCulture)
                : "unknown";
            throw new EndOfStreamException($"MT5 Python worker exited without a response (exit code {code}).");
        }

        try
        {
            return JsonDocument.Parse(line);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("MT5 Python worker returned malformed JSON.", exception);
        }
    }

    private void EnsureConnected()
    {
        ThrowIfDisposed();
        if (_process is not { HasExited: false })
            throw new InvalidOperationException("MT5 Python worker is not connected.");
    }

    private void ThrowIfDisposed() =>
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) == 1, this);

    private static void EnsureResponse(JsonElement root, string expectedType)
    {
        var type = RequiredString(root, "type");
        if (type == "error")
            throw new InvalidOperationException(OptionalString(root, "message") ?? "MT5 worker request failed.");
        if (!string.Equals(type, expectedType, StringComparison.Ordinal))
            throw new InvalidDataException($"Expected MT5 worker response '{expectedType}', received '{type}'.");
    }

    private static string RequiredString(JsonElement root, string property)
    {
        if (!root.TryGetProperty(property, out var value) || value.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(value.GetString()))
            throw new InvalidDataException($"MT5 worker response is missing '{property}'.");
        return value.GetString()!;
    }

    private static string? OptionalString(JsonElement root, string property) =>
        root.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static decimal RequiredDecimal(JsonElement root, string property)
    {
        if (!root.TryGetProperty(property, out var value) || !value.TryGetDecimal(out var result))
            throw new InvalidDataException($"MT5 worker response has invalid '{property}'.");
        return result;
    }

    private static decimal? OptionalDecimal(JsonElement root, string property) =>
        root.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Number &&
        value.TryGetDecimal(out var result) && result > 0m
            ? result
            : null;

    private static DateTimeOffset RequiredTimestamp(JsonElement root, string property)
    {
        var value = RequiredString(root, property);
        if (!DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var timestamp))
            throw new InvalidDataException($"MT5 worker response has invalid timestamp '{property}'.");
        return timestamp.ToUniversalTime();
    }

    private async Task StopProcessAsync()
    {
        var process = _process;
        _process = null;
        _input = null;
        _output = null;
        if (process is null)
            return;

        try
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync().ConfigureAwait(false);
        }
        catch (InvalidOperationException)
        {
            // The worker exited between the state check and process termination.
        }
        catch (System.ComponentModel.Win32Exception)
        {
            // The worker process was already terminated by the host.
        }
        finally
        {
            process.Dispose();
        }
    }
}

public sealed record Mt5PythonTransportOptions(
    string PythonExecutable,
    string WorkerScriptPath,
    string? TerminalPath = null,
    int PollIntervalMilliseconds = 500);
