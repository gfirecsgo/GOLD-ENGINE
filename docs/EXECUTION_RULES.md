# Execution Rules

## Current mode
**Simulation only. Live order routing does not exist in this version.** There are no broker transaction calls, and no submit/modify/cancel functionality.

## Simulated entry fills
- The simulation receives an explicit Bid/Ask quote and an instrument specification.
- Buy market fills use Ask; Sell market fills use Bid.
- Slippage is an explicit, non-negative number of ticks and is applied adversely.
- Fill prices are rounded away from the trader to the instrument tick: Buy rounds up; Sell rounds down.
- Commission is an explicit non-negative per-lot amount in the account currency and is multiplied by simulated volume.
- Spread, slippage, commission, quote, requested price, fill price, timestamp, and execution mode are retained in the fill record.
- No XAUUSD contract size, tick size/value, commission, or spread is hardcoded. Tests use synthetic TEST.SYM data.

## Simulated exits
- The entry candle cannot also trigger an exit; exit evaluation starts with a later candle to avoid look-ahead.
- A gap through a stop is filled at the candle open, representing the worse available price in that candle.
- If a candle touches both stop and target, the stop is evaluated first (conservative ordering).
- Closed positions never report a stop hit.
- Invalid OHLC candles, including zero or negative lows, are rejected by candle validation.

## Lifecycle
1. Strategy emits an explained trade intent.
2. Risk engine approves or rejects it with a reason.
3. Simulation execution applies explicit spread, slippage, commission, and fill assumptions.
4. Position manager evaluates simulated exits using later candles.
5. Audit log stores inputs, configuration version, rule identifiers, and outcome (audit infrastructure remains a later step).

## Costurada
A stop event does not authorize an opposite trade. Wait for a new, independently valid opposite Fimathe setup. If any required confirmation is missing or ambiguous, do not reverse. Never increase size to recover a loss.

## Overnight
Any overnight simulation must model session closures, spread widening, swap, margin, gaps, and liquidity. No generic end-of-day close/hold rule should override the validated methodology.

## Live-trading gate
Live execution requires a separate explicit user authorization plus broker metadata validation, demo testing, reconciliation/failure testing, kill-switch review, credential handling, monitoring, and a final mode confirmation. This gate is not implemented by this simulation work.
