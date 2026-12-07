namespace GoldEngine.Risk;

public sealed record RiskLimits(
    decimal MaximumDailyLoss,
    int MaximumOpenPositions,
    int MaximumConsecutiveLosses);

public sealed record RiskSnapshot(
    decimal RealizedDailyPnl,
    decimal UnrealizedPnl,
    int ConsecutiveLosses,
    int OpenPositions);

public sealed record RiskCheck(bool Approved, string ReasonCode, string Explanation);

public static class RiskGuard
{
    public static RiskCheck Evaluate(RiskLimits limits, RiskSnapshot snapshot)
    {
        if (limits.MaximumDailyLoss <= 0 ||
            limits.MaximumOpenPositions < 1 ||
            limits.MaximumConsecutiveLosses < 1 ||
            snapshot.ConsecutiveLosses < 0 ||
            snapshot.OpenPositions < 0)
            return new(false, "RISK_CONFIGURATION_INVALID",
                "Risk limits or account snapshot contain invalid values.");

        var totalDailyPnl = snapshot.RealizedDailyPnl + snapshot.UnrealizedPnl;
        if (totalDailyPnl <= -limits.MaximumDailyLoss)
            return new(false, "RISK_DAILY_LOSS_LIMIT",
                "Realized plus unrealized daily P/L has reached the configured loss ceiling.");

        if (snapshot.ConsecutiveLosses >= limits.MaximumConsecutiveLosses)
            return new(false, "RISK_CONSECUTIVE_LOSS_LIMIT",
                "The configured consecutive-loss limit has been reached.");

        if (snapshot.OpenPositions >= limits.MaximumOpenPositions)
            return new(false, "RISK_MAX_OPEN_POSITIONS",
                "The maximum number of simultaneous positions has been reached.");

        return new(true, "RISK_CHECK_PASSED", "All configured pre-trade risk gates passed.");
    }
}
