# Risk Management

All values below are provisional simulation settings, not a recommendation to trade.

## Provisional limits
- Reference balance: EUR 1,000.
- Risk budget per trade: EUR 2.50 (0.25%).
- Daily loss ceiling: EUR 10 (1%).
- Maximum simultaneous positions: 1.
- Stop after 2 consecutive losses.
- No martingale, grid escalation, or loss-recovery sizing.
- Daily loss includes realized and unrealized P/L and trading costs.

## Sizing requirements
Sizing must use actual broker metadata: contract size, tick size, tick value, minimum volume, volume step, stop distance, account currency conversion, spread, commission, slippage, margin, stop level, and freeze level.

The current PositionSizer is deliberately limited:
- Tick count is rounded up to the next tick to avoid understating stop distance.
- Volume increments are rounded down from the broker's minimum volume.
- The stop must be on the loss side of the entry (below entry for a buy, above entry for a sell).
- Estimated costs per 1.0 lot must be supplied explicitly; the caller must not silently assume zero costs.
- Tick value and estimated costs must be expressed in the account currency and based on verified broker data.

This is not yet a complete broker-grade risk model. Currency conversion, spread/commission/slippage decomposition, margin, maximum volume, stop/freeze constraints, and gap/slippage stress scenarios still need dedicated validation before any live-trading discussion.

If minimum tradable volume exceeds the configured risk budget, the engine must reject the trade.

## Pre-trade checks
- Market data is fresh and valid.
- Symbol/session is tradable.
- Stop distance is valid.
- Worst-case loss including costs is within budget.
- Margin and exposure limits pass.
- Daily and consecutive-loss limits pass.
- No duplicate/conflicting position exists.

## Kill switch
The simulation kill switch blocks new simulated intents. It is not represented as a live-account emergency control.
