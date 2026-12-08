# Integration status — research v1

Branch: `integration/research-backtest-v1` (target: `main`).

## How the work was stacked

All open PRs form one stacked chain from `main`, which forked once at step 22:

```
main
 └ #2 chore/fix-test-build-net10 → #3 → #4 → #5 → #6 → #7 fix/costurada-fail-closed
    └ feat/realistic-simulation-step6 → feat/audit-timeprovider-architecture-guards   (no PRs of their own)
       └ #8 → #9 → #10 … #20 (research docs) → #21 → #22 feat/financial-accounting-metrics-step22
          ├ line X: #23 → #24 → … → #29 → #30 docs/h1m1-transcript-evidence-step30 → codex/realized-slippage-cost (cbef297, no PR)
          └ line Y: #31 → #32 → #33 feat/historical-trade-lifecycle-step25
```

`#1 fix/risk-sizing-validation` branches directly from `main` and is **not** in the chain.

## What this branch integrates

- Every commit of the chain above, unchanged (history preserved, no rebase, no force-push).
- Line X including the realized-slippage fix `cbef297`.
- Line Y merged into line X. Conflicts resolved in the merge commit:
  - `GoldEngine.Backtesting.csproj`: union of references.
  - duplicate solution / test-project entries removed.
  - `docs/HISTORICAL_REPLAY.md`: both contracts kept.
  - `HistoricalTradeLifecycle` now builds trades with `SimulatedTradeCalculator`, so realized
    tick-rounded slippage is charged explicitly. Net PnL equals the fill-price result
    (new test `ChargesRealizedTickRoundedSlippageSoNetMatchesFillPrices`).
- LF line endings restored on two files that `cbef297` had converted to CRLF.

## Verified

`dotnet restore` / `build -c Release` / `test -c Release` on .NET SDK 10.0.404:
0 warnings, 0 errors, all tests pass. CI on GitHub runs the same steps.

## Usable now

- Strict CSV candle ingestion, validated deterministic replay.
- Quote-driven historical runner with a caller-supplied strategy callback.
- Single-position simulated lifecycle (entry/exit from explicit Bid/Ask, slippage, commission).
- Closed-trade accounting, metrics, scenario comparison, JSONL persistence.
- Risk: fixed-risk position sizer, pre-trade risk gate, risk guard.
- Read-only MT5 market-data **contract** and validation (no live connection).

## Pending (and why)

| Item | Why it is pending |
|---|---|
| Fimathe / Costurada signals | Rules not validated against primary course material and enough chart examples. Engines fail closed. |
| Live MT5 / StockSharp market data | Connector licensing, package versions and read-only behaviour not verified. |
| Paper trading on live data | Depends on the live market-data feed above. |
| Real broker symbol metadata (Hantec XAUUSD) | Must be read from MT5; nothing is hard-coded. |
| Tick/quote history | OHLC cannot resolve intrabar order; runner needs real Bid/Ask series. |
| Swap, currency conversion, session classification | Not inferred; caller supplies them. |
| Volume-step anchoring | `PositionSizer` now floors to multiples of `VolumeStep` starting at `MinimumVolume`, matching the MQL5 guidance. The actual Hantec XAUUSD minimum/step values still need to be read from its MT5 symbol specification. |
| `StopReversalSimulator` (reversal + martingale) | Opt-in experiment, capped, wired to nothing. Not a strategy. Owner decides whether to keep it. |

## Open-PR recommendations (owner decision)

- Merge this branch into `main` via one PR; the PRs #2–#33 are then fully contained.
- After that merge, close #2–#33 as superseded (their commits are in `main`).
- Close #1 as superseded by #4 (side check, wrong-side stop, tick alignment, max-volume cap)
  unless the volume-step anchoring above turns out to matter.
- Delete merged branches only after the merge is confirmed.
