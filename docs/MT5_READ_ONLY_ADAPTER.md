# MT5 read-only Python transport

`Mt5PythonProcessTransport` implements the existing `IReadOnlyMt5MarketDataTransport` contract by launching `tools/mt5-readonly/mt5_readonly_worker.py` as a local child process. The worker uses MetaQuotes' official Python integration and exposes only instrument metadata and completed candles. It has no transaction or order-management API.

## Requirements

- Windows with MetaTrader 5 installed and already signed in to a demo account.
- Python 3.10+ and the official MetaTrader5 package installed in that Python environment: `python -m pip install MetaTrader5`.
- The exact broker symbol name shown in Market Watch (it may have a suffix).
- The worker script path and Python executable path passed to `Mt5PythonTransportOptions`.

Credentials are not passed by GOLD ENGINE. The worker attaches to the terminal selected by `mt5.initialize()`; optionally set `TerminalPath` to select an installed terminal executable. Do not put passwords in source code or command-line arguments.

## Example

```csharp
var transport = new Mt5PythonProcessTransport(
    new Mt5PythonTransportOptions(
        PythonExecutable: "python",
        WorkerScriptPath: @"C:\path\to\GOLD-ENGINE\tools\mt5-readonly\mt5_readonly_worker.py",
        TerminalPath: null,
        PollIntervalMilliseconds: 500));
await using var adapter = new Mt5ReadOnlyAdapter(transport);
await adapter.ConnectAsync(cancellationToken);

var spec = await adapter.GetInstrumentSpecificationAsync("XAUUSDm", cancellationToken);
await foreach (var closedCandle in adapter.SubscribeCandlesAsync("XAUUSDm", "M5", cancellationToken))
{
    // Pass closed candles to caller-supplied research logic.
}
```

## Data and limits

- Symbol values come from the connected terminal/account: contract size, tick size/value, loss tick value, minimum/step/maximum volume, stop level, point size, and account currency. Missing or invalid required values fail closed.
- The worker polls position 1 (the latest completed candle) and emits each timestamp once. It never emits the current unfinished candle. Timestamps are normalized to UTC.
- This is a completed-candle stream, not a tick Bid/Ask feed. The quote-driven backtest still requires a separate explicit quote provider; this transport does not fabricate quotes or enable paper/live orders.
- The terminal must have data for the symbol/timeframe. When the market is closed, no new candles arrive.
- The connector has not been validated against the user's Hantec demo terminal in this environment. Verify the symbol name and returned metadata on that terminal before using values in a simulation.

The integration follows MetaQuotes' [Python symbol_info documentation](https://www.mql5.com/en/docs/python_metatrader5/mt5symbolinfo_py) and [copy_rates_from_pos documentation](https://www.mql5.com/en/docs/python_metatrader5/mt5copyratesfrompos_py). MT5 Python timestamps use UTC; do not apply the broker server GMT offset a second time.
