using System.Text.Json;
using TradingPlatform.Api.Data;
using TradingPlatform.Api.Models;

namespace TradingPlatform.Api.Services;

/// <summary>
/// End-of-day learning loop: scores past signals against actual price movement.
/// Phase 1: simple profitability labelling + indicator weight feedback.
/// Phase 2 (future): replace with Azure ML pipeline.
/// </summary>
public class LearningLoopService
{
    private readonly TradingDbContext _db;
    private readonly MarketDataService _market;
    private readonly ILogger<LearningLoopService> _logger;

    // Indicator weights — adjusted by the learning loop over time
    public Dictionary<string, double> IndicatorWeights { get; private set; } = new()
    {
        ["RSI"]  = 1.0,
        ["MACD"] = 1.0,
        ["BB"]   = 1.0,
        ["EMA"]  = 1.0,
        ["VWAP"] = 1.0,
    };

    public LearningLoopService(TradingDbContext db, MarketDataService market, ILogger<LearningLoopService> logger)
    {
        _db = db;
        _market = market;
        _logger = logger;
    }

    /// <summary>
    /// Scores all unscored signals older than 1 hour against current price.
    /// A BUY is profitable if current price > entryPrice.
    /// A SELL is profitable if current price < entryPrice.
    /// </summary>
    public async Task<int> RunScoringAsync()
    {
        var toScore = _db.Signals
            .Where(s => s.WasProfitable == null
                     && s.Direction != "HOLD"
                     && s.GeneratedAt < DateTime.UtcNow.AddHours(-1))
            .ToList();

        int scored = 0;
        foreach (var sig in toScore)
        {
            var current = _market.GetCurrentPrice(sig.Symbol);
            if (current == 0) continue;

            var ret = (current - sig.EntryPrice) / sig.EntryPrice * 100;
            bool profitable = sig.Direction == "BUY" ? current > sig.EntryPrice : current < sig.EntryPrice;

            sig.WasProfitable = profitable;
            sig.ActualReturn  = Math.Round(ret * (sig.Direction == "SELL" ? -1 : 1), 3);
            scored++;
        }

        if (scored > 0)
        {
            await _db.SaveChangesAsync();
            AdjustWeights();
            _logger.LogInformation("Learning loop scored {Count} signals", scored);
        }

        return scored;
    }

    private void AdjustWeights()
    {
        var scored = _db.Signals
            .Where(s => s.WasProfitable != null && s.Direction != "HOLD")
            .ToList();

        if (scored.Count < 5) return;

        // For each indicator, check if signals that had that indicator agree with direction
        // were more profitable → boost its weight
        foreach (var indicator in IndicatorWeights.Keys.ToList())
        {
            var withIndicator = scored
                .Where(s =>
                {
                    var indicators = JsonSerializer.Deserialize<Dictionary<string, decimal>>(s.IndicatorsJson)
                                     ?? new();
                    return indicator == "RSI"  ? indicators.GetValueOrDefault("RSI") < 40 || indicators.GetValueOrDefault("RSI") > 60
                         : indicator == "MACD" ? indicators.GetValueOrDefault("MACD") != 0
                         : indicator == "BB"   ? indicators.GetValueOrDefault("BB_Upper") != 0
                         : indicator == "EMA"  ? indicators.GetValueOrDefault("EMA20") != 0
                         : true;
                })
                .ToList();

            if (!withIndicator.Any()) continue;

            var accuracy = (double)withIndicator.Count(s => s.WasProfitable == true) / withIndicator.Count;
            // Adjust weight: 0.5 accuracy → shrink, 0.7+ → grow
            IndicatorWeights[indicator] = Math.Clamp(
                IndicatorWeights[indicator] * (0.5 + accuracy),
                0.3, 2.0);
        }

        _logger.LogInformation("Updated indicator weights: {Weights}",
            string.Join(", ", IndicatorWeights.Select(kv => $"{kv.Key}={kv.Value:F2}")));
    }

    public LearningStats GetStats()
    {
        var scored = _db.Signals.Where(s => s.WasProfitable != null).ToList();
        return new LearningStats
        {
            TotalScored     = scored.Count,
            Profitable      = scored.Count(s => s.WasProfitable == true),
            AccuracyPct     = scored.Count > 0
                ? Math.Round((double)scored.Count(s => s.WasProfitable == true) / scored.Count * 100, 1)
                : 0,
            AvgReturn       = scored.Count > 0
                ? Math.Round((double)scored.Average(s => s.ActualReturn ?? 0), 3)
                : 0,
            IndicatorWeights = IndicatorWeights,
        };
    }
}

public class LearningStats
{
    public int TotalScored { get; set; }
    public int Profitable { get; set; }
    public double AccuracyPct { get; set; }
    public double AvgReturn { get; set; }
    public Dictionary<string, double> IndicatorWeights { get; set; } = new();
}
