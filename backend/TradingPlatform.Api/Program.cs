using Microsoft.EntityFrameworkCore;
using TradingPlatform.Api.Data;
using TradingPlatform.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(o =>
{
    o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// SQLite — stored in the project directory for easy inspection
builder.Services.AddDbContext<TradingDbContext>(o =>
    o.UseSqlite("Data Source=trading.db"));

// Register services
builder.Services.AddSingleton<MarketDataService>();   // singleton so price state persists
builder.Services.AddScoped<SignalEngineService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<SignalPersistenceService>();
builder.Services.AddSingleton<LearningLoopService>();  // singleton to persist weights in memory

// CORS — allow the local frontend on any port
builder.Services.AddCors(o => o.AddPolicy("LocalFrontend", p =>
    p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();

// Ensure DB is created
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
    db.Database.EnsureCreated();
}

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Trading Platform API v1");
    c.RoutePrefix = "swagger";
});

app.UseCors("LocalFrontend");
app.MapControllers();

Console.WriteLine("🚀 Trading Platform API running on http://localhost:5000");
Console.WriteLine("📖 Swagger UI: http://localhost:5000/swagger");
Console.WriteLine("📊 Frontend:   open frontend/index.html in your browser");

app.Run("http://localhost:5000");
