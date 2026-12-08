# Stop reversal and martingale simulation experiment

**Status:** isolated simulation component; experimental, not a validated trading strategy  
**Reference:** user-provided H1M1 Pro demonstration and transcript  
**Instrument scope:** Forex instruments; XAUUSDm on Hantec Markets is the initial reference symbol, but all price/volume economics must come from the broker's instrument specification  
**Execution:** historical/backtest simulation only; MT5 remains read-only

## Evidence boundary

The H1M1 Pro demonstration describes a stop-triggered direction change and gives an example of doubling volume after successive stops (for example, 0.01, 0.02, 0.04, 0.08). It also describes fixed-lot and risk-based sizing as separate modes. These are claims about a third-party robot, not canonical Fimathe rules and not independently verified performance.

The transcript does not fully specify the exact channel construction, stop placement, next-entry trigger, timing, spread/commission treatment, or all reset conditions. This component therefore models only the sequence mechanics after an already-classified simulated exit. It does not generate entries or infer a signal from a stop.

## Component contract

`StopReversalSimulator` is a pure local state-transition component:

- Start with an explicit initial side and volume.
- On a simulated Stop Loss, optionally reverse side, optionally multiply volume, and propose the next simulated position.
- On Take Profit, reset to the original side and initial volume; do not automatically open another position.
- Enforce a maximum recovery level, maximum volume, and maximum cumulative loss.
- If a configured ceiling would be reached or exceeded, halt without proposing another position.
- If both options are disabled, a stop does not cause re-entry.

All monetary inputs are caller-supplied net P/L in account currency. The component does not estimate P/L, margin, broker volume steps, spread, slippage, commissions, swaps, or conversion rates. Those belong to the accounting/backtest layer and must use actual symbol metadata.

## Important separation

- This experiment is not wired into `FimatheAnalyzer`, `StrategyDecisionService`, `CosturadaEngine`, or any broker adapter.
- A stop-triggered reversal here is an experimental H1M1-style rule, not evidence that the opposite Fimathe setup is valid.
- Costurada remains independently Pending and its eligibility rules are unchanged.
- The existing risk configuration remains unchanged; this simulator requires its own explicit caps.
- No live order submission, modification, cancellation, or broker transaction capability is added.

## Validation still required

Closed-trade accounting, JSONL persistence, deterministic replay integration, and generic same-candle scenario comparison are implemented. Before interpreting performance, supply validated strategy callbacks and test on out-of-sample historical Forex data with actual bid/ask and symbol/account specifications for spread, commission, slippage, swap, gaps, margin, and volume constraints. Compare fixed lot, risk-based lot, reversal-only, martingale-only, and combined variants only when their rules and inputs are explicitly defined. Report drawdown and tail-loss behaviour, not just win rate or gross return. No profitability claim is made.
