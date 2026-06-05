using TradingPlatform.Api.Models;

namespace TradingPlatform.Api.Services;

/// <summary>
/// Simulates realistic market data using geometric Brownian motion.
/// Replace with IBAdapter calls when connecting to live Interactive Brokers.
/// </summary>
public class MarketDataService
{
    private readonly Dictionary<string, decimal> _basePrices = new()
    {
        ["AAPL"] = 189.50m,
        ["MSFT"] = 415.20m,
        ["NVDA"] = 875.40m,
        ["GOOGL"] = 175.80m,
        ["AMZN"] = 192.30m,
        ["TSLA"] = 248.60m,
        ["META"] = 512.10m,
        ["SPY"]  = 512.90m,
    };

    private readonly Dictionary<string, decimal> _volatilities = new()
    {
        ["AAPL"] = 0.012m, ["MSFT"] = 0.011m, ["NVDA"] = 0.025m,
        ["GOOGL"] = 0.013m, ["AMZN"] = 0.014m, ["TSLA"] = 0.030m,
        ["META"] = 0.018m, ["SPY"] = 0.008m,
    };

    private readonly Dictionary<string, decimal> _currentPrices = new();
    private readonly Random _rng = new(42);
    private readonly object _lock = new();

    public MarketDataService()
    {
        foreach (var kv in _basePrices)
            _currentPrices[kv.Key] = kv.Value;
    }

    public IReadOnlyList<string> Symbols => _basePrices.Keys.ToList();

    public List<Quote> GetHistoricalBars(string symbol, int days = 90)
    {
        if (!_basePrices.TryGetValue(symbol.ToUpper(), out var basePrice))
            return new();

        var vol = _volatilities.GetValueOrDefault(symbol.ToUpper(), 0.015m);
        var bars = new List<Quote>();
        var rng = new Random(symbol.GetHashCode()); // deterministic per symbol
        var price = basePrice * 0.7m; // start lower so we have a realistic trend
        var now = DateTime.UtcNow.Date;
        var startDate = now.AddDays(-days);

        for (var date = startDate; date <= now; date = date.AddDays(1))
        {
            if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;

            // Geometric Brownian Motion: drift + random shock
            var drift = 0.0003m;
            var shock = (decimal)(rng.NextDouble() * 2 - 1) * vol;
            price *= (1 + drift + shock);
            price = Math.Max(price, 1m);

            var open  = price * (1 + (decimal)(rng.NextDouble() * 0.006 - 0.003));
            var close = price;
            var high  = Math.Max(open, close) * (1 + (decimal)(rng.NextDouble() * 0.008));
            var low   = Math.Min(open, close) * (1 - (decimal)(rng.NextDouble() * 0.008));
            var vol2  = (long)(rng.NextDouble() * 20_000_000 + 5_000_000);

            bars.Add(new Quote
            {
                Symbol    = symbol.ToUpper(),
                Open      = Math.Round(open, 2),
                High      = Math.Round(high, 2),
                Low       = Math.Round(low, 2),
                Close     = Math.Round(close, 2),
                Volume    = vol2,
                Timestamp = date
            });
        }

        return bars;
    }

    public LiveQuote GetLiveQuote(string symbol)
    {
        symbol = symbol.ToUpper();
        if (!_basePrices.ContainsKey(symbol))
            return new LiveQuote { Symbol = symbol };

        lock (_lock)
        {
            var vol  = _volatilities.GetValueOrDefault(symbol, 0.015m);
            var prev = _currentPrices[symbol];
            var change = (decimal)(_rng.NextDouble() * 2 - 1) * vol * 0.3m;
            var curr = Math.Round(prev * (1 + change), 2);
            _currentPrices[symbol] = curr;

            var basePrice = _basePrices[symbol];
            return new LiveQuote
            {
                Symbol        = symbol,
                Price         = curr,
                Change        = Math.Round(curr - basePrice, 2),
                ChangePercent = Math.Round((curr - basePrice) / basePrice * 100, 2),
                Volume        = (long)(_rng.NextDouble() * 1_000_000 + 100_000),
                Timestamp     = DateTime.UtcNow
            };
        }
    }

    public List<LiveQuote> GetAllLiveQuotes() =>
        Symbols.Select(s => GetLiveQuote(s)).ToList();

    public decimal GetCurrentPrice(string symbol) =>
        _currentPrices.GetValueOrDefault(symbol.ToUpper(), 0);
}
