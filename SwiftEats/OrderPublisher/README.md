# OrderPublisher

A .NET 8 worker (console) service that polls the transactional outbox table and publishes order events to Kafka.

## Features
- Polls pending outbox rows (published = 0, attempts < MaxAttempts)
- Batch claim with row-level locking (ROWLOCK, READPAST, UPDLOCK) to allow safe multi-instance concurrency
- Publishes JSON payload to configured Kafka topic using OrderId as the message key
- Exponential backoff with jitter across attempts (calculated per record; attempts column required)
- Structured console logging
- Generic Host / DI / Options pattern
- Graceful shutdown via Ctrl+C (cancellation tokens)

## Schema Requirements
Add an `attempts` column if it doesn't exist:
```sql
ALTER TABLE outbox ADD attempts INT NOT NULL DEFAULT 0;
```
Ensure core columns: id, order_id, event_type, payload, published (bit), created_at, published_at (nullable), attempts (int).

## Configuration (appsettings.json)
```json
{
  "ConnectionStrings": { "OrdersDatabase": "Server=localhost;Database=SwiftEats;User Id=sa;Password=Your_password123;TrustServerCertificate=True;" },
  "Kafka": { "BootstrapServers": "localhost:9092", "Topic": "order-events", "Acks": "all", "EnableIdempotence": true },
  "OutboxPublisher": { "PollIntervalSeconds": 5, "BatchSize": 20, "MaxAttempts": 5, "BaseRetryDelayMilliseconds": 500, "MaxRetryDelaySeconds": 60 }
}
```
Override via environment variables (e.g. `Kafka__BootstrapServers`).

## Running Locally
```powershell
cd .\SwiftEats\OrderPublisher
$env:Kafka__BootstrapServers="localhost:9092"
$env:ConnectionStrings__OrdersDatabase="Server=localhost;Database=SwiftEats;User Id=sa;Password=Your_password123;TrustServerCertificate=True;"
dotnet run
```

## Docker
A Dockerfile already exists. Build and run with environment overrides:
```powershell
docker build -t swifteats-order-publisher .
docker run --rm -e Kafka__BootstrapServers=host.docker.internal:9092 -e ConnectionStrings__OrdersDatabase="Server=host.docker.internal;Database=SwiftEats;User Id=sa;Password=Your_password123;TrustServerCertificate=True;" swifteats-order-publisher
```

## Concurrency
Multiple instances can run. Each instance uses an UPDATE with locking hints to claim rows so only one publishes an event. A no-op update obtains the lock; others skip locked rows (READPAST).

## Retry & Backoff
Attempts increment on failure. Delay is exponential (2^(n-1) * base) with jitter, capped by MaxRetryDelaySeconds (in-memory logic). Consider adding a `next_visible_at` column to implement delayed visibility across instances if needed for large backoffs.

## Next Enhancements
- Persist `next_visible_at` for coordinated backoff
- Dead-letter table after exceeding MaxAttempts
- Structured logging to JSON and OpenTelemetry tracing
- Metrics (Prometheus) for processed / failed / lag

---
MIT Licensed.
