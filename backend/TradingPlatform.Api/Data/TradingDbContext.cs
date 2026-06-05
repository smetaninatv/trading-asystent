using Microsoft.EntityFrameworkCore;
using TradingPlatform.Api.Models;

namespace TradingPlatform.Api.Data;

public class SignalEntity
{
    public int Id { get; set; }
    public string Symbol { get; set; } = "";
    public string Direction { get; set; } = "";
    public int Confidence { get; set; }
    public decimal EntryPrice { get; set; }
    public decimal StopLoss { get; set; }
    public decimal TakeProfit { get; set; }
    public string Reason { get; set; } = "";
    public string IndicatorsJson { get; set; } = "{}";
    public DateTime GeneratedAt { get; set; }
    public bool? WasProfitable { get; set; }
    public decimal? ActualReturn { get; set; }
}

public class OrderEntity
{
    public int Id { get; set; }
    public string Symbol { get; set; } = "";
    public string Side { get; set; } = "";
    public string OrderType { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal? LimitPrice { get; set; }
    public string Status { get; set; } = "PENDING";
    public decimal? FillPrice { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? FilledAt { get; set; }
    public int? SignalId { get; set; }
}

public class TradingDbContext : DbContext
{
    public TradingDbContext(DbContextOptions<TradingDbContext> options) : base(options) { }

    public DbSet<SignalEntity> Signals => Set<SignalEntity>();
    public DbSet<OrderEntity> Orders => Set<OrderEntity>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<SignalEntity>().HasKey(x => x.Id);
        mb.Entity<OrderEntity>().HasKey(x => x.Id);
    }
}
