using System.Collections.Concurrent;

namespace GoldEngine.Core;

/// <summary>
/// Immutable audit representation of a completed strategy decision.
/// InputsJson contains the serialized decision inputs, not credentials or secrets.
/// </summary>
public sealed record DecisionAuditRecord(
    DateTimeOffset TimestampUtc,
    string Operation,
    string InputsJson,
    IReadOnlyList<string> RuleIds,
    string ReasonCode,
    DecisionStatus Status,
    string ConfigurationVersion);

public interface IDecisionAuditLog
{
    void Append(DecisionAuditRecord record);
}

/// <summary>
/// Thread-safe in-memory audit sink for research, backtests and paper simulation.
/// Durable storage can be supplied later through the same interface.
/// </summary>
public sealed class InMemoryDecisionAuditLog : IDecisionAuditLog
{
    private readonly ConcurrentQueue<DecisionAuditRecord> _records = new();

    public IReadOnlyList<DecisionAuditRecord> Records => _records.ToArray();

    public void Append(DecisionAuditRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        if (record.TimestampUtc.Offset != TimeSpan.Zero)
            throw new ArgumentException("Audit timestamps must be UTC.", nameof(record));
        if (string.IsNullOrWhiteSpace(record.Operation))
            throw new ArgumentException("Audit operation is required.", nameof(record));
        if (string.IsNullOrWhiteSpace(record.InputsJson))
            throw new ArgumentException("Serialized inputs are required.", nameof(record));
        if (record.RuleIds is null || record.RuleIds.Count == 0)
            throw new ArgumentException("At least one rule or gate identifier is required.", nameof(record));
        if (string.IsNullOrWhiteSpace(record.ReasonCode))
            throw new ArgumentException("Decision reason code is required.", nameof(record));
        if (string.IsNullOrWhiteSpace(record.ConfigurationVersion))
            throw new ArgumentException("Configuration version is required.", nameof(record));

        _records.Enqueue(record with
        {
            RuleIds = Array.AsReadOnly(record.RuleIds.ToArray())
        });
    }
}
