# Channel and Neutral Zone — Domain Model (Research)

**Status:** Research / structural only  
**Date:** 2026-12-09  
**Safety:** No automatic pivot selection. No entry signals. Visualization and audit metadata only.

---

## Purpose

The current `ReferenceChannel` stores only `Low` / `High`. Public Fimathe material treats channel construction as **contextual** (relevant support/resistance, body or wick, no universal fixed width). This document proposes an auditable model so research tools and future validated rules can record *how* a channel was marked without inventing the selection algorithm.

---

## Proposed types

```csharp
namespace GoldEngine.Core;

public enum AnchorBasis
{
    Body,
    Wick,
    Close,      // explicit when a rule uses close only
    Unspecified // fail-closed when a rule requires basis
}

public enum AnchorRole
{
    Support,
    Resistance,
    SwingHigh,
    SwingLow,
    Other
}

public enum NeutralZoneOrientation
{
    /// <summary>ZN sits below the CR (common in demonstrated uptrend structures).</summary>
    BelowReferenceChannel,

    /// <summary>ZN sits above the CR (common in demonstrated downtrend structures).</summary>
    AboveReferenceChannel,

    Unspecified
}

/// <summary>
/// One price anchor used to build a reference channel. All selection is manual
/// or caller-supplied until a validated rule defines otherwise.
/// </summary>
public sealed record ChannelAnchor(
    DateTimeOffset CandleTime,
    decimal Price,
    AnchorBasis Basis,
    AnchorRole Role,
    string? Note = null)
{
    public bool IsValid =>
        Price > 0m &&
        CandleTime != default &&
        Enum.IsDefined(Basis) &&
        Enum.IsDefined(Role);
}

/// <summary>
/// Auditable reference channel. Low/High must match the supplied anchors.
/// </summary>
public sealed record AuditableReferenceChannel(
    IReadOnlyList<ChannelAnchor> Anchors,
    decimal Low,
    decimal High,
    string Timeframe,
    string? SourceNote = null)
{
    public decimal Width => High - Low;
    public decimal Midpoint => Low + (Width / 2m); // 50% reference
    public decimal FullExtensionAbove => High + Width; // 100% projection helper
    public decimal FullExtensionBelow => Low - Width;

    public bool IsValid =>
        Anchors is { Count: > 0 } &&
        Anchors.All(a => a.IsValid) &&
        Low > 0m &&
        High > Low &&
        !string.IsNullOrWhiteSpace(Timeframe);
}

/// <summary>
/// Neutral zone geometry supplied by the researcher/operator.
/// Automatic projection algorithms remain pending.
/// </summary>
public sealed record NeutralZone(
    decimal Low,
    decimal High,
    NeutralZoneOrientation Orientation,
    AuditableReferenceChannel? SourceChannel = null,
    string? Note = null)
{
    public bool Contains(decimal price) => price >= Low && price <= High;

    public bool IsValid =>
        Low > 0m &&
        High > Low &&
        Enum.IsDefined(Orientation);
}
```

---

## Mapping to existing code

| Existing | Proposed evolution |
|---|---|
| `ReferenceChannel(Low, High)` | Keep as lightweight value; add `AuditableReferenceChannel` for research paths |
| `FimatheContext.Channel` | May accept either; audit path prefers auditable form |
| `PriceInsideNeutralZone` bool | Optionally derive from `NeutralZone.Contains(price)` when geometry is supplied |

No automatic conversion from raw candles to anchors is introduced here.

---

## Public evidence constraints

- Fixed universal channel width in points is **rejected** by the creator.
- Body and wick are both acceptable in demonstrated examples; basis must be recorded, not guessed.
- ZN is related to channel projection in examples, but universal geometry remains unconfirmed.
- Higher-timeframe context (e.g. weekly) informing lower-timeframe execution is example-backed, not a hard mandate for every family.

---

## Implementation boundary

1. Types may be added under `GoldEngine.Core` for shared use.
2. No strategy may treat the presence of a channel as an entry.
3. Pivot/anchor selection remains caller-supplied.
4. PCM M5 four-candle construction is a **separate** family and must not reuse Classic CR selection rules by assumption (see `docs/FIMATHE_VERSION_MATRIX.md`).
