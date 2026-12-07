# Architecture

## Design principles
- Deterministic, event-driven processing.
- Separate market data, strategy, risk, execution, and position management.
- The same strategy logic should be reusable for historical replay and paper simulation.
- Every decision must be explainable and auditable.
- Live order submission is explicitly excluded from the initial implementation.

## Projects
- `GoldEngine.Core`: shared domain types and trade intents.
- `GoldEngine.MarketData`: candle and instrument metadata contracts.
- `GoldEngine.Fimathe`: Fimathe concepts and rule evaluation boundary.
- `GoldEngine.Risk`: sizing and pre-trade risk validation.
- `GoldEngine.Strategy`: orchestration of Fimathe signals and risk checks.
- `GoldEngine.Execution`: simulation-only fills.
- `GoldEngine.PositionManager`: simulated position state and stop progression.
- `GoldEngine.Session`: session and rollover policy boundary.
- `GoldEngine.Tests`: automated tests.
- `GoldEngine.Dashboard`: future visualization project.

## Data flow
Market data -> normalized candles -> Fimathe analysis -> strategy intent -> risk approval -> simulation fill -> position manager -> audit record.

## Modes
1. Research / historical replay.
2. Backtest.
3. Paper simulation.
4. Live: not implemented and disabled by design.

## MT5 / StockSharp boundary
StockSharp's MT5 connector requires its terminal-side Expert Advisor/bridge and connector configuration. The official documentation describes separate market-data and transaction connections and a default MT5 bridge port of 23001. The first adapter must be read-only and must not expose order-registration methods to the strategy layer. See https://doc.stocksharp.com/en/topics/api/connectors/forex/metatrader.

## Numeric policy
Use `decimal` for prices, volume, and monetary calculations. Do not assume XAUUSD contract size, tick value, minimum lot, lot step, margin, swap, or trading hours. Read them from the connected broker's symbol specification and validate them before sizing.

## Safety
No credentials in source control. No live execution adapter. Any future live capability requires a separate explicit authorization and review.
