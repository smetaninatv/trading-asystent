namespace TradingPlatform.Api.Models;

public class Quote
{
    public string Symbol { get; set; } = "";
    public decimal Open { get; set; }
    public decimal High { get; set; }
    public decimal Low { get; set; }
    public decimal Close { get; set; }
    public long Volume { get; set; }
    public DateTime Timestamp { get; set; }
}

public class LiveQuote
{
    public string Symbol { get; set; } = "";
    public decimal Price { get; set; }
    public decimal Change { get; set; }
    public decimal ChangePercent { get; set; }
    public long Volume { get; set; }
    public DateTime Timestamp { get; set; }
}

public class Signal
{
    public int Id { get; set; }
    public string Symbol { get; set; } = "";
    public string Direction { get; set; } = ""; // BUY / SELL / HOLD
    public int Confidence { get; set; }          // 0-100
    public decimal EntryPrice { get; set; }
    public decimal StopLoss { get; set; }
    public decimal TakeProfit { get; set; }
    public string Reason { get; set; } = "";
    public Dictionary<string, decimal> Indicators { get; set; } = new();
    public DateTime GeneratedAt { get; set; }
    public bool? WasProfitable { get; set; }     // set by learning loop
    public decimal? ActualReturn { get; set; }
}

public class Order
{
    public int Id { get; set; }
    public string Symbol { get; set; } = "";
    public string Side { get; set; } = "";        // BUY / SELL
    public string OrderType { get; set; } = "";   // MARKET / LIMIT
    public decimal Quantity { get; set; }
    public decimal? LimitPrice { get; set; }
    public string Status { get; set; } = "PENDING";
    public decimal? FillPrice { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? FilledAt { get; set; }
    public int? SignalId { get; set; }
}

public class Position
{
    public string Symbol { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal AvgCost { get; set; }
    public decimal CurrentPrice { get; set; }
    public decimal UnrealizedPnl => (CurrentPrice - AvgCost) * Quantity;
    public decimal UnrealizedPnlPct => AvgCost > 0 ? (CurrentPrice - AvgCost) / AvgCost * 100 : 0;
}

public class IndicatorSnapshot
{
    public decimal? Rsi { get; set; }
    public decimal? MacdLine { get; set; }
    public decimal? MacdSignal { get; set; }
    public decimal? MacdHistogram { get; set; }
    public decimal? BbUpper { get; set; }
    public decimal? BbMiddle { get; set; }
    public decimal? BbLower { get; set; }
    public decimal? Ema20 { get; set; }
    public decimal? Ema50 { get; set; }
    public decimal? Vwap { get; set; }
    public decimal? Atr { get; set; }
}

public class ExecuteOrderRequest
{
    public string Symbol { get; set; } = "";
    public string Side { get; set; } = "";
    public decimal Quantity { get; set; }
    public string OrderType { get; set; } = "MARKET";
    public decimal? LimitPrice { get; set; }
    public int? SignalId { get; set; }
}

public class DailyStats
{
    public int TotalSignals { get; set; }
    public int BuySignals { get; set; }
    public int SellSignals { get; set; }
    public int OrdersFilled { get; set; }
    public decimal DailyPnl { get; set; }
    public int ScoredSignals { get; set; }
    public int ProfitableSignals { get; set; }
    public double AccuracyPct => ScoredSignals > 0 ? (double)ProfitableSignals / ScoredSignals * 100 : 0;
}
