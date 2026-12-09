# PCM M5 — Structural Notes (Research Only)

**Status:** Structural candidate notes, not an executable specification  
**Date:** 2026-12-09  
**Safety:** FimatheAnalyzer and any PCM path remain `NoTrade`. No signals.

---

## What public material supports

| Topic | Public statement | Engine implication |
|---|---|---|
| Four candles | Count four consecutive candles from a reference level to form an opening channel, then project a first cycle | Model `FourCandleWindow` as data only |
| After take | Restart the four-candle count from the take candle | State machine candidate for research simulation |
| After stop | Rebuild channel from the stop candle (strong public/community indication) | Must not auto-reverse; only rebuild structure |
| Marking time | No magical clock time; pick a routine and stay consistent | Config: operator session preference, never hardcoded |
| Minimum channel size | No mandatory minimum; adjust lot size to channel width | Sizing policy, not a validity threshold hardcoded in points |
| Outside opening hours | Opening channel + first cycle can be marked at other liquid times | Session filters are configuration, not universal law |

---

## Explicitly still PENDING

1. Exact entry trigger (close beyond first cycle, retest, etc.)
2. Body vs wick for the four-candle high/low
3. Stop placement rule (“fora da caixinha”) as deterministic structure
4. Target / partial exit rules
5. Invalidation before entry
6. Timezone and broker-server mapping for any operator-chosen window
7. Whether PCM shares any Costurada rules (default: **no**, keep separate)

---

## Suggested research type (not wired to strategy)

```csharp
public sealed record FourCandleWindow(
    IReadOnlyList<Candle> Candles, // exactly 4, closed, chronological
    DateTimeOffset AnchorStart,
    string Timeframe);

public sealed record PcmOpeningStructure(
    FourCandleWindow Window,
    decimal ChannelLow,
    decimal ChannelHigh,
    decimal FirstCycleHigh,
    decimal FirstCycleLow,
    string Notes);
```

Rebuild rules after take/stop may be simulated in isolated experiments without emitting `TradeIntent`.

---

## Separation rule

PCM M5, Classic CR/ZN, Cycle Theory, CA/C1/C2 and Costurada keep separate version identifiers and audit operation names. Shared infrastructure (risk, accounting, replay) is allowed; shared triggers are not.
