# GOLD ENGINE

Advanced algorithmic trading research engine for Forex, initially focused on XAUUSD, built with C#/.NET.

## Objectives
- Research and implement the Fimathe methodology, including its Costurada reversal concept.
- Connect to MetaTrader 5 through a properly validated market-data-only integration.
- Provide deterministic backtesting, paper simulation, risk controls, position management, and auditable decisions.
- Keep strategy rules explicit, testable, and traceable to validated source material.

## Safety status
**Research / simulation only. Live order execution is disabled and out of scope until explicitly authorized.** No real-account credentials or trading secrets belong in this repository.

## Current assumptions
- Instrument scope: Forex; initial reference symbol XAUUSDm.
- Broker/platform target: Hantec Markets via MetaTrader 5.
- Language/runtime: C# / .NET.
- Timeframes and session rules are provisional and must be validated.
- Broker-specific contract size, tick value, volume limits, margin, sessions, fees, and swap must be read from the actual MT5 symbol specification; never hard-code assumed values.

## Repository map
- src/: application and domain projects.
- tests/: automated tests.
- docs/: strategy rulebook, architecture, risk, execution, and integration constraints.

## Development status
The solution includes separate Fimathe and Costurada engines, a risk guard, a simulation executor with conservative fill/exit assumptions, decision auditing, architecture-safety tests, a validating read-only MT5 market-data boundary, and deterministic historical-candle replay infrastructure.

Fimathe evaluation intentionally fails closed while exact entry rules remain unvalidated. The MT5 adapter currently provides a narrow transport contract and validation layer; it is **not** a live-connected MT5/StockSharp bridge. StockSharp package references and broker connectivity remain deferred until a market-data-only session can be independently verified. The connector must not expose transaction or order capabilities.

An isolated `StopReversalSimulator` now models optional stop-triggered direction reversal and martingale volume progression with explicit level, volume, and cumulative-loss ceilings. It is not connected to the Fimathe or Costurada decision engines and does not submit orders.

`FinancialBacktestRunner` connects validated historical candle replay to the isolated accounting module through caller-supplied callbacks. Its comparison mode evaluates named variants sequentially against the same candle stream; callbacks provide closed simulated trades, while the runner generates no signals and infers no fills.

No profitable performance is claimed. Strategy fidelity is incomplete until ambiguous rules are confirmed against primary source material and chart examples.

## Research and experiment documentation
- docs/FIMATHE_KNOWLEDGE_BASE.md: evidence and known methodology concepts.
- docs/FIMATHE_PUBLIC_RESEARCH.md: public-source research register.
- docs/FIMATHE_VERSION_MATRIX.md: separation of Classic CR/ZN, Cycle Theory, PCM M5, CA/C1/C2 and management families.
- docs/PCM_M5_XAUUSD_RESEARCH.md: preliminary PCM M5/XAUUSD evidence register, open questions and acceptance criteria.
- docs/THIRD_PARTY_PCM_IMPLEMENTATION_COMPARISON.md: third-party implementation claims, separated from creator-canonical rules.
- docs/CREATOR_PCM_FOLLOWUP_LESSON_QUEUE.md: creator-channel lesson metadata prioritized for primary-source review.
- docs/H1M1_STOP_REVERSAL_MARTINGALE_EXPERIMENT.md: isolated H1M1-style reversal and martingale simulation contract.
- docs/FINANCIAL_ACCOUNTING.md: explicit closed-trade accounting, metric semantics, and JSONL persistence.
- docs/FINANCIAL_BACKTEST_REPLAY.md: callback boundary between validated candle replay and financial accounting.

## Build and test

    dotnet restore GOLD-ENGINE.slnx
    dotnet build GOLD-ENGINE.slnx -c Release
    dotnet test GOLD-ENGINE.slnx -c Release

GitHub Actions runs restore, build, and tests on branch pushes and pull requests. Steps 15–20 add source-review documentation only. Step 21 adds an isolated simulation experiment. Steps 22–29 add closed-trade accounting, fill-based cost decomposition, JSONL persistence, callback replay, scenario comparison, and explicit currency/volume records; they do not enable Fimathe or Costurada signals or change their runtime decision paths.
