# TradeDesk — Local Trading Signal Platform

Day/swing trading signal platform with real technical analysis (RSI, MACD, Bollinger Bands, EMA, VWAP, ATR), simulated market data, one-click order execution, and a daily learning loop that scores its own predictions.

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- A modern browser (Chrome/Edge/Firefox)

No Node.js, no Angular CLI, no npm required for this local version.

## Quick Start

### 1. Start the backend

```bash
cd backend/TradingPlatform.Api
dotnet run
```

API starts at **http://localhost:5000**  
Swagger UI at **http://localhost:5000/swagger**

A `trading.db` SQLite file is created automatically in that directory.

### 2. Open the frontend

Open `frontend/index.html` directly in your browser.

That's it. No build step needed.

---

## How to use

1. **Scan all** (top right) — runs technical analysis on all 8 symbols and generates signals
2. **Click any symbol** in the left panel — see full indicator breakdown + price chart
3. **Execute order** — place a market or limit order from the right panel, or use the ⚡ quick-execute button on a signal
4. **Score signals** (top right) — runs the learning loop: scores all signals older than 1 hour against current price, updates indicator weights

---

## Architecture

```
frontend/index.html        Vanilla JS + Chart.js — no build step
backend/
  TradingPlatform.Api/
    Services/
      MarketDataService.cs    Simulated OHLCV via Geometric Brownian Motion
      SignalEngineService.cs  RSI · MACD · Bollinger Bands · EMA · VWAP · ATR
      OrderService.cs         Simulated fill + position tracking
      LearningLoopService.cs  EOD signal scoring + indicator weight adjustment
    Data/
      TradingDbContext.cs     SQLite via EF Core
    Controllers/
      Controllers.cs          REST API endpoints
```

---

## Connecting to Interactive Brokers (next step)

Replace `MarketDataService.GetHistoricalBars()` and `GetLiveQuote()` with calls to IBApi:

```csharp
// Add to .csproj:
// <PackageReference Include="InteractiveBrokers.IBApi" Version="10.19.1" />

var client = new EClientSocket(wrapper, signal);
client.eConnect("127.0.0.1", 4002, clientId: 1); // 4002 = paper trading
client.reqHistoricalData(reqId, contract, endDateTime, durationStr, barSizeSetting, whatToShow, useRTH, formatDate, keepUpToDate, null);
```

IBApi package: https://www.nuget.org/packages/InteractiveBrokers.IBApi

---

## API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/market/quotes` | All live quotes |
| GET | `/api/market/bars/{symbol}?days=90` | Historical OHLCV bars |
| GET | `/api/signals/scan` | Scan all symbols, save signals |
| GET | `/api/signals/scan/{symbol}` | Scan single symbol |
| GET | `/api/signals/history?limit=50` | Recent signal history |
| GET | `/api/signals/indicators/{symbol}` | Raw indicator snapshot |
| POST | `/api/orders` | Place an order |
| GET | `/api/orders` | Order blotter |
| GET | `/api/orders/positions` | Open positions + P&L |
| POST | `/api/learning/run` | Run EOD scoring loop |
| GET | `/api/learning/stats` | Accuracy + indicator weights |
