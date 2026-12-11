# Demo orders

On 2026-12-11 the owner allowed MT5 market orders **on a demo account only**. This document describes what exists, what it refuses and how to use it. No strategy sends orders yet: entries wait until Fimathe is validated from the owner's own material.

## What exists

| Part | Where | Does |
|------|-------|------|
| Demo order worker | `tools/mt5-demo-trade/mt5_demo_trade_worker.py` | JSON-lines bridge to the official `MetaTrader5` package. Separate from the read-only worker, which is unchanged. |
| Guard | `GoldEngine.LiveExecution.DemoOrderGuard` | Pre-send checks for one `TradeIntent`. |
| Executor | `GoldEngine.LiveExecution.DemoOrderExecutor` | Fresh account and risk state, then the guard, then the order, then the journal. |
| Transport | `GoldEngine.LiveExecution.Mt5DemoTradeProcessTransport` | Runs the worker, one request at a time, each with a timeout. |
| Console | `GoldEngine.Tools.DemoTrade` | `status` and `close-all`. It has **no command that opens a position**. |

## Safety layers

1. **Demo only, twice.** The worker checks `account_info().trade_mode` on connect and again before every order or close; real and contest accounts are refused. The C# guard refuses any account the worker does not report as demo.
2. **No credentials.** The worker never logs in. Log in to the demo account in the MT5 terminal yourself. The worker reports only account mode, currency, balance and equity: no login number, name or server.
3. **Own positions only.** Every order carries the configured magic number. Listing, closing and the daily result only count positions and deals with that magic number.
4. **Stop required.** An opening order without a stop loss is refused by the guard, the transport and the worker.
5. **Guard checks** (`DemoOrderGuard.Check`), in order: kill switch off; limits valid; spec valid; demo account; account currency equals the spec currency; symbol matches; volume on the broker grid and at most `MaxVolume`; entry, stop and target on the tick grid; stop on the losing side and outside the broker stops level; target on the profitable side; open positions below `MaxOpenPositions`; and today's worst case inside `MaxDailyLoss`.
6. **Daily loss worst case** = today's closed result (costs included, since 00:00 UTC) + open losses (open profit gives no extra room) − this trade's loss at its stop (`LossTickValue`).
7. **`order_check` before `order_send`.** A failed check never sends. Anything other than `TRADE_RETCODE_DONE` is an error.
8. **Kill switch** is read before every order. Closing positions still works with it on, because closing only reduces risk.
9. **Journal.** Every decision is appended to a JSON Lines file: rejected (with the reason), sent (deal, order, price, volume) or failed (with the error).
10. **Unknown outcomes.** If an order gets no answer within the request timeout, the worker is stopped and the error says the outcome is unknown: check positions and history in the terminal before doing anything else.
11. **Isolation.** Only `GoldEngine.Tools.DemoTrade` references `GoldEngine.LiveExecution`; neither references a strategy, Fimathe, Costurada or the backtester. An architecture test enforces this.

## Use

Open the MT5 terminal, log in to a **demo** account, then:

```powershell
dotnet run --project src/GoldEngine.Tools.DemoTrade -c Release -- status --worker tools/mt5-demo-trade/mt5_demo_trade_worker.py --symbol XAUUSD --magic 7310001
```

```powershell
dotnet run --project src/GoldEngine.Tools.DemoTrade -c Release -- close-all --worker tools/mt5-demo-trade/mt5_demo_trade_worker.py --symbol XAUUSD --magic 7310001 --journal demo-orders.jsonl
```

Options: `--python <exe>` (default `python`), `--terminal-path <terminal64.exe>`, `--deviation <points>` (default 10). Exit codes: 0 done, 1 failed (message on stderr), 2 bad arguments.

## Not done

- No strategy is wired to the executor. Fimathe stays NoTrade and Costurada stays Pending until their rules are validated from primary sources. `plumbing-test` is a backtest check and must never send orders.
- No live loop, no kill-switch file option in the console and no limits file yet; those come with the first validated strategy.
- Real accounts need a separate, explicit decision by the owner.
- Nothing here has run against a terminal yet: all tests use a fake `MetaTrader5` module or a fake worker.
