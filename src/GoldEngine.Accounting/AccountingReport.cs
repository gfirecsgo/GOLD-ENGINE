namespace GoldEngine.Accounting;

public sealed record AccountingMetrics(
    int TradeCount,
    decimal GrossPnl,
    decimal SpreadCosts,
    decimal CommissionCosts,
    decimal SlippageCosts,
    decimal SwapCosts,
    decimal OtherFees,
    decimal NetPnl,
    decimal? ProfitFactor,
    decimal MaximumDrawdown,
    decimal? MaximumDrawdownPercent,
    decimal? WinRate,
    decimal? Expectancy,
    int MaximumConsecutiveLosses);

public sealed record SessionAccountingMetrics(string Session, AccountingMetrics Metrics);

public sealed record AccountingReport(
    IReadOnlyList<SimulatedTrade> Trades,
    AccountingMetrics Overall,
    IReadOnlyList<SessionAccountingMetrics> Sessions);

/// <summary>Builds deterministic realized-PnL metrics from closed trades.</summary>
public static class AccountingReportBuilder
{
    public static AccountingReport Build(IEnumerable<SimulatedTrade> trades)
    {
        ArgumentNullException.ThrowIfNull(trades);

        var ordered = trades.ToArray();
        foreach (var trade in ordered)
        {
            ArgumentNullException.ThrowIfNull(trade);
            trade.Validate();
        }

        var duplicateId = ordered.GroupBy(t => t.TradeId, StringComparer.Ordinal)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicateId is not null)
            throw new ArgumentException($"Duplicate trade ID '{duplicateId.Key}'.", nameof(trades));

        Array.Sort(ordered, static (left, right) =>
        {
            var byExit = left.ExitTime.CompareTo(right.ExitTime);
            return byExit != 0 ? byExit : StringComparer.Ordinal.Compare(left.TradeId, right.TradeId);
        });

        var sessions = ordered
            .GroupBy(t => t.Session, StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new SessionAccountingMetrics(group.Key, Calculate(group)))
            .ToArray();

        return new AccountingReport(ordered, Calculate(ordered), sessions);
    }

    private static AccountingMetrics Calculate(IEnumerable<SimulatedTrade> source)
    {
        var trades = source.ToArray();
        var winners = trades.Where(t => t.NetPnl > 0m).ToArray();
        var losers = trades.Where(t => t.NetPnl < 0m).ToArray();
        var grossWins = winners.Sum(t => t.NetPnl);
        var grossLosses = -losers.Sum(t => t.NetPnl);

        decimal equity = 0m;
        decimal peak = 0m;
        decimal maxDrawdown = 0m;
        decimal maxDrawdownPercent = 0m;
        var hasPercentageDrawdown = false;
        var currentLossStreak = 0;
        var maxLossStreak = 0;

        foreach (var trade in trades)
        {
            equity += trade.NetPnl;
            if (equity > peak)
                peak = equity;

            var drawdown = peak - equity;
            if (drawdown > maxDrawdown)
                maxDrawdown = drawdown;
            if (peak > 0m)
            {
                var percentage = drawdown / peak * 100m;
                if (!hasPercentageDrawdown || percentage > maxDrawdownPercent)
                    maxDrawdownPercent = percentage;
                hasPercentageDrawdown = true;
            }

            if (trade.NetPnl < 0m)
            {
                currentLossStreak++;
                maxLossStreak = Math.Max(maxLossStreak, currentLossStreak);
            }
            else
            {
                currentLossStreak = 0;
            }
        }

        var count = trades.Length;
        return new AccountingMetrics(
            count,
            trades.Sum(t => t.GrossPnl),
            trades.Sum(t => t.SpreadCost),
            trades.Sum(t => t.CommissionCost),
            trades.Sum(t => t.SlippageCost),
            trades.Sum(t => t.SwapCost),
            trades.Sum(t => t.OtherFees),
            trades.Sum(t => t.NetPnl),
            grossLosses > 0m ? grossWins / grossLosses : null,
            maxDrawdown,
            hasPercentageDrawdown ? maxDrawdownPercent : null,
            count > 0 ? (decimal)winners.Length / count * 100m : null,
            count > 0 ? trades.Sum(t => t.NetPnl) / count : null,
            maxLossStreak);
    }
}
