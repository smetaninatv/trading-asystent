using Skender.Stock.Indicators;
using TradingPlatform.Api.Models;

namespace TradingPlatform.Api.Services;

/// <summary>
/// Computes RSI, MACD, Bollinger Bands, EMA crossovers, VWAP, ATR.
/// Generates BUY/SELL/HOLD signals with confidence scoring.
/// </summary>
public class SignalEngineService
{
    private readonly MarketDataService _market;
    private readonly ILogger<SignalEngineService> _logger;

    public SignalEngineService(MarketDataService market, ILogger<SignalEngineService> logger)
    {
        _market = market;
        _logger = logger;
    }

    public Signal GenerateSignal(string symbol)
    {
        var bars = _market.GetHistoricalBars(symbol, 120);
        if (bars.Count < 60)
            return new Signal { Symbol = symbol, Direction = "HOLD", Reason = "Insufficient data" };

        var quotes = bars.Select(b => new Skender.Stock.Indicators.Quote
        {
            Date   = b.Timestamp,
            Open   = b.Open,
            High   = b.High,
            Low    = b.Low,
            Close  = b.Close,
            Volume = b.Volume
        }).ToList();

        // ── Indicators ──────────────────────────────────────────────────
        var rsiResults  = quotes.GetRsi(14).ToList();
        var macdResults = quotes.GetMacd(12, 26, 9).ToList();
        var bbResults   = quotes.GetBollingerBands(20, 2).ToList();
        var ema20Results = quotes.GetEma(20).ToList();
        var ema50Results = quotes.GetEma(50).ToList();
        var atrResults  = quotes.GetAtr(14).ToList();

        var last = quotes.Last();
        var rsi  = (decimal?)rsiResults.LastOrDefault()?.Rsi;
        var macd = macdResults.LastOrDefault();
        var bb   = bbResults.LastOrDefault();
        var ema20 = (decimal?)ema20Results.LastOrDefault()?.Ema;
        var ema50 = (decimal?)ema50Results.LastOrDefault()?.Ema;
        var atr  = (decimal?)atrResults.LastOrDefault()?.Atr;

        // Simple VWAP (today's session approximation using last 20 bars)
        var recent20 = bars.TakeLast(20).ToList();
        var vwap = recent20.Sum(b => (b.High + b.Low + b.Close) / 3 * b.Volume)
                 / (decimal)recent20.Sum(b => b.Volume);

        var price = _market.GetCurrentPrice(symbol);
        if (price == 0) price = last.Close;

        // ── Scoring ─────────────────────────────────────────────────────
        int bullScore = 0, bearScore = 0;
        var reasons = new List<string>();

        // RSI
        if (rsi.HasValue)
        {
            if (rsi < 30)  { bullScore += 25; reasons.Add($"RSI oversold ({rsi:F1})"); }
            else if (rsi < 45) { bullScore += 10; }
            else if (rsi > 70) { bearScore += 25; reasons.Add($"RSI overbought ({rsi:F1})"); }
            else if (rsi > 55) { bearScore += 10; }
        }

        // MACD crossover
        if (macd?.Macd.HasValue == true && macd.Signal.HasValue)
        {
            var macdVal = (decimal)macd.Macd!.Value;
            var sigVal  = (decimal)macd.Signal!.Value;
            if (macdVal > sigVal && macdVal > 0) { bullScore += 20; reasons.Add("MACD bullish crossover"); }
            else if (macdVal < sigVal && macdVal < 0) { bearScore += 20; reasons.Add("MACD bearish crossover"); }
            else if (macdVal > sigVal) { bullScore += 10; }
            else { bearScore += 10; }
        }

        // Bollinger Bands
        if (bb?.LowerBand.HasValue == true && bb.UpperBand.HasValue)
        {
            var bbL = (decimal)bb.LowerBand!.Value;
            var bbU = (decimal)bb.UpperBand!.Value;
            if (price < bbL) { bullScore += 20; reasons.Add("Price below lower Bollinger Band"); }
            else if (price > bbU) { bearScore += 20; reasons.Add("Price above upper Bollinger Band"); }
        }

        // EMA crossover
        if (ema20.HasValue && ema50.HasValue)
        {
            if (ema20 > ema50) { bullScore += 15; reasons.Add("EMA20 above EMA50 (uptrend)"); }
            else { bearScore += 15; reasons.Add("EMA20 below EMA50 (downtrend)"); }
        }

        // VWAP
        if (price > vwap) { bullScore += 10; }
        else { bearScore += 10; reasons.Add("Price below VWAP"); }

        // ── Decision ────────────────────────────────────────────────────
        string direction;
        int confidence;

        if (bullScore > bearScore + 15)
        {
            direction  = "BUY";
            confidence = Math.Min(95, 40 + bullScore);
        }
        else if (bearScore > bullScore + 15)
        {
            direction  = "SELL";
            confidence = Math.Min(95, 40 + bearScore);
        }
        else
        {
            direction  = "HOLD";
            confidence = 50;
            reasons.Clear();
            reasons.Add("Mixed signals — no clear edge");
        }

        var atrVal = atr ?? price * 0.015m;

        return new Signal
        {
            Symbol      = symbol.ToUpper(),
            Direction   = direction,
            Confidence  = confidence,
            EntryPrice  = Math.Round(price, 2),
            StopLoss    = direction == "BUY"
                ? Math.Round(price - atrVal * 1.5m, 2)
                : Math.Round(price + atrVal * 1.5m, 2),
            TakeProfit  = direction == "BUY"
                ? Math.Round(price + atrVal * 3m, 2)
                : Math.Round(price - atrVal * 3m, 2),
            Reason      = string.Join("; ", reasons),
            Indicators  = new Dictionary<string, decimal>
            {
                ["RSI"]           = rsi.HasValue ? Math.Round(rsi.Value, 1) : 0,
                ["MACD"]          = macd?.Macd.HasValue == true ? Math.Round((decimal)macd.Macd!.Value, 4) : 0,
                ["MACD_Signal"]   = macd?.Signal.HasValue == true ? Math.Round((decimal)macd.Signal!.Value, 4) : 0,
                ["BB_Upper"]      = bb?.UpperBand.HasValue == true ? Math.Round((decimal)bb.UpperBand!.Value, 2) : 0,
                ["BB_Lower"]      = bb?.LowerBand.HasValue == true ? Math.Round((decimal)bb.LowerBand!.Value, 2) : 0,
                ["EMA20"]         = ema20.HasValue ? Math.Round(ema20.Value, 2) : 0,
                ["EMA50"]         = ema50.HasValue ? Math.Round(ema50.Value, 2) : 0,
                ["VWAP"]          = Math.Round(vwap, 2),
                ["ATR"]           = atr.HasValue ? Math.Round(atr.Value, 2) : 0,
                ["BullScore"]     = bullScore,
                ["BearScore"]     = bearScore,
            },
            GeneratedAt = DateTime.UtcNow
        };
    }

    public List<Signal> GenerateAllSignals() =>
        _market.Symbols.Select(s =>
        {
            try { return GenerateSignal(s); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Signal generation failed for {Symbol}", s);
                return new Signal { Symbol = s, Direction = "HOLD", Reason = "Error" };
            }
        }).ToList();

    public IndicatorSnapshot GetIndicators(string symbol)
    {
        var sig = GenerateSignal(symbol);
        return new IndicatorSnapshot
        {
            Rsi          = sig.Indicators.GetValueOrDefault("RSI"),
            MacdLine     = sig.Indicators.GetValueOrDefault("MACD"),
            MacdSignal   = sig.Indicators.GetValueOrDefault("MACD_Signal"),
            MacdHistogram = sig.Indicators.GetValueOrDefault("MACD") - sig.Indicators.GetValueOrDefault("MACD_Signal"),
            BbUpper      = sig.Indicators.GetValueOrDefault("BB_Upper"),
            BbLower      = sig.Indicators.GetValueOrDefault("BB_Lower"),
            Ema20        = sig.Indicators.GetValueOrDefault("EMA20"),
            Ema50        = sig.Indicators.GetValueOrDefault("EMA50"),
            Vwap         = sig.Indicators.GetValueOrDefault("VWAP"),
            Atr          = sig.Indicators.GetValueOrDefault("ATR"),
        };
    }
}
