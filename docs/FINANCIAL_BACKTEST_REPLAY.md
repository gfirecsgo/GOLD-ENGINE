# Financial accounting in candle replay

`GoldEngine.Backtesting.FinancialBacktestRunner` connects the existing validated historical candle replay to `GoldEngine.Accounting`.

- The replay validates candle shape and strictly increasing source timestamps; it does not sort, repair, or synthesize input.
- A caller-supplied callback receives each candle sequentially and returns zero or more already closed `SimulatedTrade` records.
- The callback remains responsible for all strategy, entry, fill, exit, session labeling, gross PnL, and monetary-cost assumptions. The runner does not infer a candle timestamp's open/close meaning or enforce a candle-to-trade timestamp relationship.
- The runner validates every trade and rejects duplicate trade IDs rather than overwriting them. A replay failure or callback exception propagates, and no partial result is returned.
- On successful completion, the result contains the processed candle count and the deterministic accounting report. An empty replay returns an empty report with the established empty-data semantics.
- This layer does not select or compare fixed lot, dynamic sizing, or martingale variants. A scenario can be run with its own callback and explicitly supplied trade outcomes; no strategy outcome is generated here.

The runner is independent of Fimathe, Costurada, MT5, and `StopReversalSimulator`. It adds no order path or external dependencies.
