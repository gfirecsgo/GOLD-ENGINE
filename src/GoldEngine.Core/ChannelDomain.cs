namespace GoldEngine.Core;

/// <summary>
/// How a price level was taken from a candle. Selection remains caller-supplied
/// until a validated rule defines an automatic basis.
/// </summary>
public enum AnchorBasis
{
    Body,
    Wick,
    Close,
    Unspecified
}

public enum AnchorRole
{
    Support,
    Resistance,
    SwingHigh,
    SwingLow,
    Other
}

/// <summary>
/// Relative placement of the neutral zone versus the reference channel.
/// Drawn from demonstrated structures; not a universal automatic rule.
/// </summary>
public enum NeutralZoneOrientation
{
    BelowReferenceChannel,
    AboveReferenceChannel,
    Unspecified
}

/// <summary>
/// Classification of price action after a stop, for Costurada research/audit.
/// See docs/COSTURADA_CANDIDATE_SPEC.md. Does not authorise a trade by itself.
/// </summary>
public enum PostStopClassification
{
    InsideZN,
    OutsideZN_NewCR,
    ReturnedToOriginalCR,
    Unclassified
}

/// <summary>
/// One explicit anchor used when marking a reference channel.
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
/// Auditable reference channel with provenance. Does not generate entries.
/// </summary>
public sealed record AuditableReferenceChannel(
    IReadOnlyList<ChannelAnchor> Anchors,
    decimal Low,
    decimal High,
    string Timeframe,
    string? SourceNote = null)
{
    public decimal Width => High - Low;

    public decimal Midpoint => Low + (Width / 2m);

    public bool IsValid =>
        Anchors is { Count: > 0 } &&
        Anchors.All(static a => a.IsValid) &&
        Low > 0m &&
        High > Low &&
        !string.IsNullOrWhiteSpace(Timeframe);
}

/// <summary>
/// Caller-supplied neutral zone geometry for research and fail-closed checks.
/// </summary>
public sealed record NeutralZone(
    decimal Low,
    decimal High,
    NeutralZoneOrientation Orientation,
    string? Note = null)
{
    public bool Contains(decimal price) => price >= Low && price <= High;

    public bool IsValid =>
        Low > 0m &&
        High > Low &&
        Enum.IsDefined(Orientation);
}

/// <summary>
/// Optional market context attached to a Costurada candidate for audit.
/// While Costurada rules remain Pending, presence of this context never alone
/// produces an eligible trade.
/// </summary>
public sealed record CosturadaMarketContext(
    PostStopClassification Classification,
    decimal? ActiveChannelLow,
    decimal? ActiveChannelHigh,
    decimal? FiftyPercentLevel,
    string? ConfirmingTimeframe,
    DateTimeOffset? ConfirmingCandleCloseTime)
{
    public bool HasFiftyPercentLevel =>
        FiftyPercentLevel is > 0m &&
        ActiveChannelLow is > 0m &&
        ActiveChannelHigh is { } high &&
        ActiveChannelLow < high;
}
