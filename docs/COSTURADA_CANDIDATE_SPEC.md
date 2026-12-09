# Costurada — Candidate Specification v0.1

**Status:** Candidate / OwnerReview  
**Date:** 2026-12-09  
**Scope:** Classic post-stop Costurada eligibility only  
**Safety:** Research and simulation only. `CosturadaRuleStatus` remains `Pending`. No signals are enabled by this document.

This specification consolidates public creator lessons (Marcelo Ferreira — Fimathe) with the existing GOLD ENGINE fail-closed gates. Clauses marked **CONFIRMED** are strongly supported by public material. Clauses marked **CANDIDATE** need owner chart review. Clauses marked **PENDING** must not be implemented as triggers.

---

## 1. Non-negotiable constraints (already in code)

| ID | Rule | Source tag |
|---|---|---|
| C-2 | A stop hit alone never authorises a reversal or new entry. | K — already enforced |
| C-3e | Independent pre-trade risk must approve any eligible signal. | K — already enforced via `StrategyDecisionService.EvaluateCosturada` |
| C-3f | While rule-set status is not `ConfirmedByOwner`, every evaluation fails closed. | K — already enforced |
| C-7 | A second stop while a setup is pending moves the engine to `Blocked` until `Reset()`. | K — already enforced |
| R-2 | No martingale, no loss-based volume increase, no automatic reverse-after-stop. | K — already enforced |

These constraints stay even if every candidate clause below is later confirmed.

---

## 2. Candidate operational sequence

### 2.1 Preconditions

| ID | Clause | Status |
|---|---|---|
| CC-1 | A complete `StopEvent(Symbol, StoppedSide, StopPrice, Time)` is recorded. | CONFIRMED (engine) |
| CC-2 | Engine state is `AwaitingQualifiedOppositeSetup` (exactly one unresolved stop). | CONFIRMED (engine) |
| CC-3 | Candidate symbol matches the engine symbol. | CONFIRMED (engine) |
| CC-4 | Proposed side is the opposite of `StoppedSide`. | CONFIRMED (engine) |

### 2.2 Post-stop candle observation

Public lessons repeatedly require waiting for a **closed candle** after the stop before deciding.

| ID | Clause | Status |
|---|---|---|
| CC-5 | Observe the candle that contains or immediately follows the stop (`CandleCloseTime >= Stop.Time`). | CANDIDATE |
| CC-6 | Classification uses **close price**, not wick extremes alone. | CANDIDATE |
| CC-7 | Timeframe of the confirming candle is configuration-owned (e.g. M15 or M5). It must be recorded in the audit record. | CANDIDATE |

### 2.3 Three post-stop classifications (public pattern)

From the 2020 Costurada lesson and consistent later explanations, three situations appear after a stop:

| Code | Classification | Public description | Status |
|---|---|---|---|
| `InsideZN` | Close inside the Zona Neutra | Wait for a valid ZN breakout / technical confirmation before costura | CANDIDATE |
| `OutsideZN_NewCR` | Close outside ZN into a new reference channel region | Evaluate the opposite setup against the new structure | CANDIDATE |
| `ReturnedToOriginalCR` | Price returns into the original CR after the stop | Require a close beyond the **50%** of the active channel in the costura direction | CANDIDATE |

| ID | Clause | Status |
|---|---|---|
| CC-8 | Every Costurada candidate must carry exactly one `PostStopClassification`. | CANDIDATE |
| CC-9 | For `ReturnedToOriginalCR` (and as a common practical rule): compute the 50% level of the active CR at stop time; require a later **closed** candle beyond that level in the opposite direction. | CANDIDATE |
| CC-10 | For `InsideZN`: require `NeutralZoneBreakoutConfirmed == true` on a closed candle (already partially modelled). | CANDIDATE |
| CC-11 | For `OutsideZN_NewCR`: require an independently valid opposite Fimathe context on the new structure (not invented geometry). | CANDIDATE |

### 2.4 Independent Fimathe and risk gates

| ID | Clause | Status |
|---|---|---|
| CC-12 | `OppositeFimatheDecision.Status == Approved` and side matches the costura side. | CONFIRMED (engine) — today always fails because Fimathe is pending |
| CC-13 | `PreTradeRisk` must approve volume, daily room, consecutive losses, max positions. | CONFIRMED (engine) |
| CC-14 | Result is an **eligible simulation intent only**, never an order. | CONFIRMED (architecture) |

### 2.5 Limits and session behaviour

| ID | Clause | Status |
|---|---|---|
| CC-15 | After 2 consecutive stops in the same session context, prefer evaluation halt / higher scrutiny. | CANDIDATE (creator guidance 2025) |
| CC-16 | After 3 consecutive stops, prefer stopping the session and preserving capital. | CANDIDATE (creator guidance 2025) |
| CC-17 | Maximum consecutive Costuradas and exact session boundary are **PENDING** until owner defines them. Engine may expose optional ceilings but must default to fail-closed when unset. | PENDING |
| CC-18 | Signal expiry (how many candles after the stop the costura window remains valid) is **PENDING**. Do not invent a candle count. | PENDING |

---

## 3. Proposed domain additions (no signal change)

```csharp
public enum PostStopClassification
{
    InsideZN,
    OutsideZN_NewCR,
    ReturnedToOriginalCR,
    Unclassified // fail-closed when required
}

public sealed record CosturadaMarketContext(
    PostStopClassification Classification,
    decimal? ActiveChannelLow,
    decimal? ActiveChannelHigh,
    decimal? FiftyPercentLevel,
    string ConfirmingTimeframe,
    DateTimeOffset ConfirmingCandleCloseTime);
```

Extend `CosturadaCandidate` with optional `CosturadaMarketContext`. While `CosturadaRuleStatus` is `Pending`, the engine continues to reject with `COSTURADA_RULES_PENDING` even when context is fully filled.

New reason codes (fail-closed only):

| Reason code | When |
|---|---|
| `COSTURADA_POST_STOP_UNCLASSIFIED` | Classification missing or `Unclassified` |
| `COSTURADA_FIFTY_PERCENT_NOT_BROKEN` | Required 50% close not confirmed |
| `COSTURADA_CONFIRMING_TIMEFRAME_MISSING` | Timeframe not provided |
| `COSTURADA_SESSION_STOP_LIMIT` | Optional consecutive-stop ceiling reached |

---

## 4. Owner review checklist

Mark each item ✅ only with a primary source (course material or annotated chart) and a reproducible example:

- [ ] Confirm the three post-stop classifications against at least two XAUUSD (or chosen instrument) charts
- [ ] Confirm whether stop → close temporal order is mandatory or preferred
- [ ] Confirm the timeframe of the confirming candle for the intended operational setup
- [ ] Confirm 50% measurement basis (channel high/low at stop time vs. another reference)
- [ ] Confirm max consecutive costuras / session halt policy
- [ ] Confirm expiry window or explicitly accept “no expiry until Reset”
- [ ] Provide at least one **no-costura** example (stop taken, conditions fail)
- [ ] Explicitly set `CosturadaRuleStatus.ConfirmedByOwner` only after the above

Until every mandatory item is checked, the implementation must remain fail-closed.

---

## 5. Public source register (discovery, not authority)

| Source | Role |
|---|---|
| [COSTURADA: o que é e como aplicar?](https://www.youtube.com/watch?v=33cbXpqv-k8) (2024) | Recent overview |
| [AULA COMPLETA DE COSTURADA](https://www.youtube.com/watch?v=odzs3bj7THQ) (2022) | Chapters: risk, first candle, GBPUSD, subcycle |
| [Os Segredos da Costurada](https://youtu.be/hF2nrtVK68o) (2021) | Reasoning after a stop |
| [A famosa COSTURADA na FIMATHE](https://www.youtube.com/watch?v=CtUxkM5qMAU) (2021) | 50% close confirmation language |
| [Como fazer uma costurada](https://www.youtube.com/watch?v=W0DdtTUaPII) (2020) | Three situations after stop |
| [Qual LIMITE de uma COSTURADA?](https://www.youtube.com/watch?v=Bgm3zvPpKgA) (2025) | Management limits guidance |

Robot-manual triggers (stop + ZN close) are **secondary** and insufficient alone.

---

## 6. Implementation boundary

1. Do not set `CosturadaRuleStatus.ConfirmedByOwner` in this branch.
2. Do not connect Costurada to live or paper order submission.
3. Do not merge PCM M5, Cycle Theory, or CA/C1/C2 triggers into Costurada.
4. Fimathe entry logic remains `NoTrade` until its own validated rule set exists.
5. Any code that records `PostStopClassification` is for audit and future gates only.

---

## 7. Promotion path

```
Candidate (this doc)
    → Owner chart review + checklist complete
    → Versioned rule file (e.g. COSTURADA_v1.md) with fixtures
    → Unit + replay tests for each classification and reject path
    → Owner sets ConfirmedByOwner
    → Still simulation-only until a separate live-trading authorization
```
