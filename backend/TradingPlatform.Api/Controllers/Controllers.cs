using Microsoft.AspNetCore.Mvc;
using TradingPlatform.Api.Models;
using TradingPlatform.Api.Services;

namespace TradingPlatform.Api.Controllers;

// ── Market Data ──────────────────────────────────────────────────────────────

[ApiController]
[Route("api/market")]
public class MarketController : ControllerBase
{
    private readonly MarketDataService _market;

    public MarketController(MarketDataService market) => _market = market;

    [HttpGet("quotes")]
    public ActionResult<List<LiveQuote>> GetAllQuotes() =>
        Ok(_market.GetAllLiveQuotes());

    [HttpGet("quotes/{symbol}")]
    public ActionResult<LiveQuote> GetQuote(string symbol) =>
        Ok(_market.GetLiveQuote(symbol));

    [HttpGet("bars/{symbol}")]
    public ActionResult<List<Quote>> GetBars(string symbol, [FromQuery] int days = 90) =>
        Ok(_market.GetHistoricalBars(symbol, days));

    [HttpGet("symbols")]
    public ActionResult<List<string>> GetSymbols() =>
        Ok(_market.Symbols);
}

// ── Signals ──────────────────────────────────────────────────────────────────

[ApiController]
[Route("api/signals")]
public class SignalsController : ControllerBase
{
    private readonly SignalEngineService _engine;
    private readonly SignalPersistenceService _persistence;

    public SignalsController(SignalEngineService engine, SignalPersistenceService persistence)
    {
        _engine = engine;
        _persistence = persistence;
    }

    [HttpGet("scan")]
    public async Task<ActionResult<List<Signal>>> ScanAll()
    {
        var signals = _engine.GenerateAllSignals();
        var saved = new List<Signal>();
        foreach (var s in signals)
            saved.Add(await _persistence.SaveSignalAsync(s));
        return Ok(saved);
    }

    [HttpGet("scan/{symbol}")]
    public async Task<ActionResult<Signal>> ScanSymbol(string symbol)
    {
        var signal = _engine.GenerateSignal(symbol);
        var saved = await _persistence.SaveSignalAsync(signal);
        return Ok(saved);
    }

    [HttpGet("history")]
    public ActionResult<List<Signal>> GetHistory([FromQuery] int limit = 50) =>
        Ok(_persistence.GetRecentSignals(limit));

    [HttpGet("indicators/{symbol}")]
    public ActionResult<IndicatorSnapshot> GetIndicators(string symbol) =>
        Ok(_engine.GetIndicators(symbol));

    [HttpGet("stats")]
    public ActionResult<DailyStats> GetStats() =>
        Ok(_persistence.GetDailyStats());
}

// ── Orders ───────────────────────────────────────────────────────────────────

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly OrderService _orders;

    public OrdersController(OrderService orders) => _orders = orders;

    [HttpPost]
    public async Task<ActionResult<Order>> PlaceOrder([FromBody] ExecuteOrderRequest req)
    {
        try
        {
            var order = await _orders.PlaceOrderAsync(req);
            return Ok(order);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet]
    public async Task<ActionResult<List<Order>>> GetOrders([FromQuery] int limit = 50) =>
        Ok(await _orders.GetOrdersAsync(limit));

    [HttpGet("positions")]
    public ActionResult<List<Position>> GetPositions() =>
        Ok(_orders.GetPositions());
}

// ── Learning Loop ────────────────────────────────────────────────────────────

[ApiController]
[Route("api/learning")]
public class LearningController : ControllerBase
{
    private readonly LearningLoopService _learning;

    public LearningController(LearningLoopService learning) => _learning = learning;

    [HttpPost("run")]
    public async Task<ActionResult> RunLearning()
    {
        var count = await _learning.RunScoringAsync();
        return Ok(new { scored = count, message = $"Scored {count} signals" });
    }

    [HttpGet("stats")]
    public ActionResult<LearningStats> GetStats() =>
        Ok(_learning.GetStats());
}
