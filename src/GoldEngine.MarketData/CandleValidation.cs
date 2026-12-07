using GoldEngine.Core;

namespace GoldEngine.MarketData;

public static class CandleValidation
{
    public static bool IsUsable(Candle candle) =>
        candle.IsValid && candle.Time != default && candle.Close > 0;
}
