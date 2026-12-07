# GOLD ENGINE

Advanced algorithmic trading research engine for XAUUSD (Gold), built with C#/.NET.

## Objectives
- Research and implement the Fimathe methodology, including its Costurada reversal concept.
- Connect to MetaTrader 5 through a properly validated StockSharp integration.
- Provide deterministic backtesting, paper simulation, risk controls, position management, and auditable decisions.
- Keep strategy rules explicit, testable, and traceable to validated source material.

## Safety status
**Research / simulation only. Live order execution is disabled and out of scope until explicitly authorized.** No real-account credentials or trading secrets belong in this repository.

## Current assumptions
- Instrument: XAUUSD.
- Broker/platform target: Hantec Markets via MetaTrader 5.
- Language/runtime: C# / .NET.
- Initial research timeframes H1/M15 are provisional and must be validated.
- Broker-specific contract size, tick value, volume limits, margin, sessions, fees, and swap must be read from the actual MT5 symbol specification; never hard-code assumed values.

## Repository map
- `src/`: application and domain projects.
- `tests/`: automated tests.
- `docs/`: strategy rulebook, architecture, risk, and execution constraints.

## Development status
This repository starts with architecture and rule documentation. No profitable performance is claimed. Strategy fidelity is incomplete until all ambiguous Fimathe rules are confirmed against the user's primary course materials and chart examples.

## Build
The initial .NET 10 solution scaffold is present, including separate Fimathe and Costurada engines, a risk guard, a simulation executor, a read-only MT5 adapter contract, and an xUnit test project. Fimathe evaluation intentionally fails closed while exact entry rules remain unvalidated. StockSharp package references and live MT5 connectivity are deferred until connector licensing, package versions, and read-only behavior are verified. Build/test execution has not yet been run in this environment.
