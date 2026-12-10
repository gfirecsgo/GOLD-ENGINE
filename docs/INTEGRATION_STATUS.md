# Integration status — research/backtest v1

Current baseline: `main`. Research/backtest v1 is integrated; the latest validated changes are in PRs #34 through #37.

## Integration history

The development work was delivered as a stacked chain from `main`, with a fork at step 22. PR #34 integrated the research/backtest work from PRs #2–#33 plus the realized-slippage fix. PR #35 fixed volume-step anchoring. PR #37 added a local read-only MT5 Python transport for symbol metadata and completed candles.

`#1 fix/risk-sizing-validation` was a separate branch and was not merged.

## What main contains

- Strict CSV candle ingestion and validated deterministic historical replay.
- Quote-driven backtest runner using a caller-supplied strategy callback.
- Single-position simulated lifecycle with explicit Bid/Ask, slippage and commissions.
- Closed-trade accounting, metrics, scenario comparison and JSONL persistence.
- Fixed-risk position sizing, pre-trade risk checks and risk guard.
- A read-only MT5 Python process transport for terminal metadata and completed candles; it requires local Windows MT5/Python setup and has not been verified against the user's Hantec demo terminal.
- Position volume is rounded down on steps anchored at the broker minimum, including the maximum-volume cap.
- Read-only historical Bid/Ask tick download through the same MT5 adapter (`GetHistoricalTicksAsync`), a strict tick CSV format (`HistoricalTickCsv`) for reproducible runs, and `TickQuoteProvider`, which feeds one no-look-ahead quote per candle to the backtest runner.
- `GoldEngine.Tools.TickExport`, a read-only console that downloads a tick range from the logged-in MT5 terminal and saves it as tick CSV, printing the count and the first/last tick time (see `docs/MT5_READ_ONLY_ADAPTER.md`).
- Optional tick-exit mode: `HistoricalTradeLifecycle` can check stop/target on every tick between candles, in time order, with ticks from `TickQuoteProvider.GetCandleTicksAsync` (long exits at Bid, short at Ask). The default stays one snapshot quote per candle (see `docs/HISTORICAL_REPLAY.md`).

## Validation

GitHub Actions on `main` at commit `7a4f04995ee8569ac84c85c9a4b5928daf51250c` using .NET SDK 10.0.404:

- `dotnet restore GOLD-ENGINE.slnx` — passed.
- `dotnet build GOLD-ENGINE.slnx -c Release` — passed, 0 warnings and 0 errors.
- `dotnet test GOLD-ENGINE.slnx -c Release` — 392 passed, 0 failed, 0 skipped.

[View the main CI run](https://github.com/gfirecsgo/GOLD-ENGINE/actions/runs/48122552462).

## Usable now

- Historical CSV replay and deterministic quote-driven backtesting for a callback supplied by the user.
- Single simulated position at a time; the runner does not invent a strategy, intrabar path or fills.
- Accounting, scenario comparisons, JSONL persistence and risk sizing.

## Pending

| Item | Why it is pending |
|---|---|
| Fimathe / Costurada signals | Rules have not been validated against primary course material and enough chart examples. Fimathe fails closed; Costurada remains pending. |
| Run against the real terminal | Candle and tick download are implemented and tested with fake workers only. They must be run once on the user's Windows MT5 demo terminal to confirm symbol name, metadata, tick coverage and timestamps. |
| MT5 connect timeout | With the MetaTrader5 package installed but no terminal running, `initialize` can wait indefinitely; `Mt5PythonProcessTransport.ConnectAsync` has no timeout of its own yet. Open and log in to MT5 before running the tick export. |
| Paper trading | Needs a live strategy feed and validated signals; not ready. |
| Hantec XAUUSD metadata and tick files | Must be downloaded from the actual MT5 terminal with the new tick download; no broker values are assumed. |
| Swap, currency conversion and session classification | Not inferred; the backtest caller must supply these explicitly. |
| Stop-reversal/martingale experiment | It remains capped, isolated, opt-in and disconnected from the strategy engines. It is not an active strategy. |

## Pull-request and branch cleanup

- PR #34 integrated research/backtest v1; PR #35 integrated the volume-step fix; PR #37 added the read-only MT5 Python candle transport.
- PRs #2–#33 are closed as superseded by PR #34.
- PR #1 is closed and unmerged. Its branch is preserved; its minimum-anchored volume-step behavior is implemented in PR #35.
- Historical branches are preserved; none were deleted.
