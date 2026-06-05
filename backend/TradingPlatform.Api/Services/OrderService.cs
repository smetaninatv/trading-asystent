using System.Text.Json;
using TradingPlatform.Api.Data;
using TradingPlatform.Api.Models;

namespace TradingPlatform.Api.Services;

/// <summary>
/// Handles order placement (simulated fill) and portfolio tracking.
/// Replace SimulateFill with real IB TWS API calls when ready.
/// </summary>
public class OrderService
{
    private readonly TradingDbContext _db;
    private readonly MarketDataService _market;
    private readonly ILogger<OrderService> _logger;

    public OrderService(TradingDbContext db, MarketDataService market, ILogger<OrderService> logger)
    {
        _db = db;
        _market = market;
        _logger = logger;
    }

    public async Task<Order> PlaceOrderAsync(ExecuteOrderRequest req)
    {
        var price = _market.GetCurrentPrice(req.Symbol);
        if (price == 0) throw new InvalidOperationException($"No price available for {req.Symbol}");

        // Basic risk guard: max $50k notional per order
        var notional = price * req.Quantity;
        if (notional > 50_000)
            throw new InvalidOperationException($"Order notional ${notional:N0} exceeds $50,000 limit");

        var entity = new OrderEntity
        {
            Symbol    = req.Symbol.ToUpper(),
            Side      = req.Side.ToUpper(),
            OrderType = req.OrderType.ToUpper(),
            Quantity  = req.Quantity,
            LimitPrice = req.LimitPrice,
            Status    = "PENDING",
            CreatedAt = DateTime.UtcNow,
            SignalId  = req.SignalId,
        };

        _db.Orders.Add(entity);
        await _db.SaveChangesAsync();

        // Simulate immediate fill (replace with IB EClientSocket.placeOrder)
        await SimulateFillAsync(entity, price);
        return MapOrder(entity);
    }

    private async Task SimulateFillAsync(OrderEntity entity, decimal currentPrice)
    {
        // Market orders fill immediately at current price ± small slippage
        // Limit orders only fill if price crosses the limit
        decimal fillPrice;
        bool filled;

        if (entity.OrderType == "MARKET")
        {
            var slippage = currentPrice * 0.0002m; // 2bps
            fillPrice = entity.Side == "BUY"
                ? currentPrice + slippage
                : currentPrice - slippage;
            filled = true;
        }
        else // LIMIT
        {
            fillPrice = entity.LimitPrice ?? currentPrice;
            filled = entity.Side == "BUY"
                ? currentPrice <= fillPrice
                : currentPrice >= fillPrice;
        }

        entity.Status    = filled ? "FILLED" : "OPEN";
        entity.FillPrice = filled ? Math.Round(fillPrice, 2) : null;
        entity.FilledAt  = filled ? DateTime.UtcNow : null;

        await _db.SaveChangesAsync();
        _logger.LogInformation("Order {Id} {Status} @ {Price}", entity.Id, entity.Status, entity.FillPrice);
    }

    public async Task<List<Order>> GetOrdersAsync(int limit = 50)
    {
        var entities = _db.Orders
            .OrderByDescending(o => o.CreatedAt)
            .Take(limit)
            .ToList();
        return entities.Select(MapOrder).ToList();
    }

    public List<Position> GetPositions()
    {
        var filled = _db.Orders
            .Where(o => o.Status == "FILLED")
            .ToList();

        var positions = new Dictionary<string, (decimal qty, decimal cost)>();

        foreach (var o in filled.OrderBy(o => o.FilledAt))
        {
            var qty = o.Side == "BUY" ? o.Quantity : -o.Quantity;
            var cost = o.FillPrice ?? 0;
            if (!positions.ContainsKey(o.Symbol))
                positions[o.Symbol] = (0, 0);

            var (curQty, curCost) = positions[o.Symbol];
            var newQty = curQty + qty;

            if (newQty == 0)
            { positions[o.Symbol] = (0, 0); continue; }

            // Weighted avg cost
            var newCost = newQty > 0
                ? (curQty * curCost + qty * cost) / newQty
                : curCost;

            positions[o.Symbol] = (newQty, newCost);
        }

        return positions
            .Where(p => p.Value.qty != 0)
            .Select(p => new Position
            {
                Symbol       = p.Key,
                Quantity     = p.Value.qty,
                AvgCost      = Math.Round(p.Value.cost, 2),
                CurrentPrice = _market.GetCurrentPrice(p.Key),
            })
            .ToList();
    }

    private static Order MapOrder(OrderEntity e) => new()
    {
        Id         = e.Id,
        Symbol     = e.Symbol,
        Side       = e.Side,
        OrderType  = e.OrderType,
        Quantity   = e.Quantity,
        LimitPrice = e.LimitPrice,
        Status     = e.Status,
        FillPrice  = e.FillPrice,
        CreatedAt  = e.CreatedAt,
        FilledAt   = e.FilledAt,
        SignalId   = e.SignalId,
    };
}
