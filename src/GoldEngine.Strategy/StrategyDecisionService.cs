using GoldEngine.Core;
using GoldEngine.Fimathe;

namespace GoldEngine.Strategy;

/// <summary>
/// Coordinates the strategy layer. It deliberately fails closed while
/// Fimathe entry and Costurada rules remain unvalidated.
/// </summary>
public sealed class StrategyDecisionService(FimatheAnalyzer analyzer)
{
    public Decision Evaluate(FimatheContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return analyzer.Evaluate(context);
    }
}
