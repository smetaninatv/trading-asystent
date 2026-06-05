using System.Text.Json;
using TradingPlatform.Api.Data;
using TradingPlatform.Api.Models;

namespace TradingPlatform.Api.Services;

public class SignalPersistenceService
{
    private readonly TradingDbContext _db;

    public SignalPersistenceService(TradingDbContext db) => _db = db;

    public async Task<Signal> SaveSignalAsync(Signal signal)
    {
        var entity = new SignalEntity
        {
            Symbol        = signal.Symbol,
            Direction     = signal.Direction,
            Confidence    = signal.Confidence,
            EntryPrice    = signal.EntryPrice,
            StopLoss      = signal.StopLoss,
            TakeProfit    = signal.TakeProfit,
            Reason        = signal.Reason,
            IndicatorsJson = JsonSerializer.Serialize(signal.Indicators),
            GeneratedAt   = signal.GeneratedAt,
        };
        _db.Signals.Add(entity);
        await _db.SaveChangesAsync();
        signal.Id = entity.Id;
        return signal;
    }

    public List<Signal> GetRecentSignals(int limit = 50) =>
        _db.Signals
            .OrderByDescending(s => s.GeneratedAt)
            .Take(limit)
            .ToList()
            .Select(MapSignal)
            .ToList();

    public DailyStats GetDailyStats()
    {
        var today = DateTime.UtcNow.Date;
        var todaySignals = _db.Signals
            .Where(s => s.GeneratedAt >= today)
            .ToList();
        var todayOrders = _db.Orders
            .Where(o => o.CreatedAt >= today && o.Status == "FILLED")
            .ToList();
        var scoredAll = _db.Signals
            .Where(s => s.WasProfitable != null)
            .ToList();

        return new DailyStats
        {
            TotalSignals    = todaySignals.Count,
            BuySignals      = todaySignals.Count(s => s.Direction == "BUY"),
            SellSignals     = todaySignals.Count(s => s.Direction == "SELL"),
            OrdersFilled    = todayOrders.Count,
            DailyPnl        = todayOrders.Sum(o => 0m), // simplified
            ScoredSignals   = scoredAll.Count,
            ProfitableSignals = scoredAll.Count(s => s.WasProfitable == true),
        };
    }

    private static Signal MapSignal(SignalEntity e)
    {
        Dictionary<string, decimal> indicators;
        try { indicators = JsonSerializer.Deserialize<Dictionary<string, decimal>>(e.IndicatorsJson) ?? new(); }
        catch { indicators = new(); }

        return new Signal
        {
            Id            = e.Id,
            Symbol        = e.Symbol,
            Direction     = e.Direction,
            Confidence    = e.Confidence,
            EntryPrice    = e.EntryPrice,
            StopLoss      = e.StopLoss,
            TakeProfit    = e.TakeProfit,
            Reason        = e.Reason,
            Indicators    = indicators,
            GeneratedAt   = e.GeneratedAt,
            WasProfitable = e.WasProfitable,
            ActualReturn  = e.ActualReturn,
        };
    }
}
