# SwiftEats Backend Architecture (Extended)

## Technology Stack Update (2025)

- **Order Creation Service:** Implemented as an ASP.NET Web API using .NET 8. Supports Docker for containerized deployment.
- **Outbox Publisher Service:** Implemented as a .NET 8 Console Application. Supports Docker for containerized deployment.
- **Payment Processor Service:** .NET 8 Console Application that consumes `OrderCreated` events, performs (mocked) payment processing, writes Payment + Outbox in one transaction.
- **Payment Outbox Publisher Service:** .NET 8 Console Application that publishes `PaymentCompleted` (and optional `PaymentFailed`) events from the payment outbox to Kafka.
- **Database:** Microsoft SQL Server (orders, order_items, outbox tables).
- **Message Broker:** Kafka (recommended), RabbitMQ, or AWS SQS.

Both services are designed for cloud-native deployment and can be orchestrated using Docker Compose or Kubernetes.

## Order Service: Transactional Outbox Pattern


### Overview
The Order Service uses the **Transactional Outbox Pattern** to ensure reliable, consistent event publishing when processing new orders.

### Workflow

1. **Order Creation**
    - When a customer places an order, the Order Service:
        - Saves the order to the `orders` table.
        - Saves an event record to the `outbox` table.
        - Both actions occur in a single database transaction. If either fails, the transaction is rolled back.

2. **Outbox Publisher Service**
    - A separate service (Outbox Publisher) periodically scans the `outbox` table for new events.
    - For each event:
        - Publishes the event to the message broker (e.g., Kafka, RabbitMQ, AWS SQS).
        - Marks the event as published or deletes it from the outbox table after successful delivery.
    - If publishing fails, the event remains in the outbox table and will be retried.

### Benefits
- **Atomicity:** Ensures that orders and events are always in sync.
- **Reliability:** Prevents lost events and guarantees downstream processing.
- **Scalability:** Decouples order processing from event publishing.

### Example Tables

#### Orders Table
| id | customer_id | status   | created_at |
|----|-------------|----------|------------|
| 1  | 101         | PENDING  | ...        |

#### Outbox Table
| id | order_id | event_type    | payload           | published | created_at |
|----|----------|---------------|-------------------|-----------|------------|
| 1  | 1        | OrderCreated  | {...order data...}| false     | ...        |

---

## Components

- **Order Service:** Handles order creation and writes to both tables in a transaction.
- **Order Creation Service (ASP.NET Web API, .NET 8):** Handles order creation and writes to both tables in a transaction. Runs in a Docker container.
- **Outbox Publisher Service (.NET 8 Console App):** Reads from the outbox table and publishes events to the broker. Runs in a Docker container.


## Message Broker

 **Kafka:** Used for reliable, high-throughput, scalable event delivery to downstream services (payment, inventory, notifications, etc.). Kafka is recommended for SwiftEats due to its strong ordering guarantees, durability, and ability to handle large-scale real-time event streaming.
 **RabbitMQ/AWS SQS:** Used for reliable, scalable event delivery to downstream services (payment, inventory, notifications, etc.).


This architecture ensures reliable, scalable, and consistent order processing using an event-driven approach with the transactional outbox pattern.


## Database Schema

### Orders Table (Microsoft SQL Server)
| Column       | Type              | Description                                    |
|--------------|-------------------|------------------------------------------------|
| id           | BIGINT PRIMARY KEY| Unique order ID                                |
| customer_id  | BIGINT            | Reference to customer                          |
| status       | NVARCHAR(50)      | Order status (e.g., PENDING, CONFIRMED, FAILED)|
| total_amount | DECIMAL(18,2)     | Total price of the order                       |
| created_at   | DATETIME2         | Order creation time                            |
| updated_at   | DATETIME2         | Last update time                               |

### Order Items Table (Microsoft SQL Server)
| Column     | Type              | Description                        |
|------------|-------------------|------------------------------------|
| id         | BIGINT PRIMARY KEY| Unique item ID                     |
| order_id   | BIGINT            | Reference to order                 |
| item_id    | BIGINT            | Reference to menu item             |
| quantity   | INT               | Number of units ordered            |
| price      | DECIMAL(18,2)     | Price per unit at order time       |

### Outbox Table (Microsoft SQL Server)
| Column       | Type              | Description                        |
|--------------|-------------------|------------------------------------|
| id           | BIGINT PRIMARY KEY| Unique outbox event ID             |
| order_id     | BIGINT            | Reference to order                 |
| event_type   | NVARCHAR(50)      | Type of event (e.g., OrderCreated) |
| payload      | NVARCHAR(MAX)     | Event data (order details, etc.)   |
| published    | BIT               | Whether event has been published   |
| created_at   | DATETIME2         | Event creation time                |
| published_at | DATETIME2         | Time event was published           |

---

## Create Order API

### Endpoint
`POST /api/orders`

### Request Payload
```json
{
  "idempotency_key": "abc123-unique-key",
  "customer_id": 67890,
  "items": [
    { "item_id": 1, "quantity": 2 },
    { "item_id": 2, "quantity": 1 }
  ],
  "delivery_address": "123 Main St, City",
  "contact_phone": "+1234567890",
  "payment_method": "Credit Card",
  "special_instructions": "Leave at the door"
}
```

### Idempotency
- The API requires an `idempotency_key` to prevent duplicate orders from repeated requests.
- The backend stores and checks this key for each request. If a request with the same key was already processed, it returns the original result.

### Example Outbox Payload
```json
{
  "order_id": 12345,
  "customer_id": 67890,
  "status": "PENDING",
  "total_amount": 49.99,
  "created_at": "2025-09-19T12:34:56Z",
  "items": [
    { "item_id": 1, "name": "Pizza", "quantity": 2, "price": 15.00 },
    { "item_id": 2, "name": "Soda", "quantity": 1, "price": 2.99 }
  ],
  "delivery_address": "123 Main St, City",
  "contact_phone": "+1234567890",
  "payment_method": "Credit Card"
}
```

---

## Components

- **Order Service:** Handles order creation and writes to both tables in a transaction.
- **Outbox Publisher Service:** Reads from the outbox table and publishes events to the broker.

---

## Message Broker

- **Kafka/RabbitMQ/AWS SQS:** Used for reliable, scalable event delivery to downstream services (payment, inventory, notifications, etc.).

---

## Kafka Partitioning & Consumers

- **Partitioning:** The Kafka topic for order events will use a single partition. This guarantees strict global ordering of all events.
- **Consumers:** There will be one consumer in the consumer group, ensuring all events are processed in order.
- **Scalability Note:** This setup is ideal for low-to-moderate throughput and strict ordering. For higher throughput, consider increasing partitions and consumers in the future.

---

## Summary

This architecture ensures reliable, scalable, and consistent order processing using an event-driven approach with the transactional outbox pattern.

---

# Payment Service Architecture (New)

## Overview
The payment domain is implemented via TWO console applications following the same transactional outbox principles used by the Order Service:

1. **Payment Processor Service** (consumer):
   - Subscribes to `OrderCreated` events on the `order-events` Kafka topic.
   - Performs mocked payment authorization/capture.
   - Persists a `Payment` record and an outbox event (e.g., `PaymentCompleted` or `PaymentFailed`) atomically in SQL Server.
2. **Payment Outbox Publisher Service** (publisher):
   - Periodically scans the payment outbox table for unpublished events.
   - Publishes them to Kafka (default topic: `payment-events`, optionally also `order-events` with an `OrderCompleted` event type if downstream consumers expect order lifecycle events there).
   - Marks events as published (or records failure for retry / DLQ).

This separation keeps payment processing latency and external gateway concerns isolated from the publishing reliability loop, mirroring the existing outbox design for orders.

## Event Flow
1. `OrderCreated` produced by Order domain (already in place).
2. Payment Processor consumes `OrderCreated` (keyed by `order_id`).
3. Creates `Payment` row with status `PENDING` → executes mocked gateway → transitions to `COMPLETED` or `FAILED` within the same unit of work that also writes an outbox row.
4. Payment Outbox Publisher reads unpublished rows and emits a `PaymentCompleted` (or `PaymentFailed`) event.
5. Downstream services (e.g., notification, fulfillment) consume payment events. Optionally an `OrderCompleted` event can be emitted for order lifecycle progression if required.

## Topics
- Input: `order-events` (consumed by Payment Processor; event_type discriminator identifies `OrderCreated`).
- Output (primary): `payment-events` (`PaymentCompleted`, `PaymentFailed`).
- Optional Output: `order-events` (`OrderCompleted`) if maintaining a single canonical order lifecycle stream.

## Event Contracts (JSON Example)
`PaymentCompleted`:
```json
{
  "event_id": "uuid",
  "event_type": "PaymentCompleted",
  "schema_version": 1,
  "occurred_at": "2025-09-20T12:00:00Z",
  "order_id": 12345,
  "payment": {
    "id": 777,
    "amount": 49.99,
    "currency": "USD",
    "method": "CreditCard",
    "status": "COMPLETED"
  },
  "trace_id": "trace-uuid",
  "producer": "payment-processor"
}
```

`PaymentFailed`:
```json
{
  "event_id": "uuid",
  "event_type": "PaymentFailed",
  "schema_version": 1,
  "occurred_at": "2025-09-20T12:00:02Z",
  "order_id": 12345,
  "payment": {
    "id": 778,
    "amount": 49.99,
    "currency": "USD",
    "method": "CreditCard",
    "status": "FAILED",
    "failure_code": "DECLINED",
    "failure_message": "Card declined"
  },
  "retryable": false,
  "trace_id": "trace-uuid",
  "producer": "payment-processor"
}
```

If emitting `OrderCompleted` on the order topic, keep it minimal and reference the payment:
```json
{
  "event_id": "uuid",
  "event_type": "OrderCompleted",
  "order_id": 12345,
  "payment_id": 777,
  "occurred_at": "2025-09-20T12:00:00Z"
}
```

## Payment Database Schema
### Payments Table
| Column          | Type               | Description                                   |
|-----------------|--------------------|-----------------------------------------------|
| id              | BIGINT PRIMARY KEY | Unique payment ID                             |
| order_id        | BIGINT UNIQUE      | Associated order (enforces idempotency)       |
| amount          | DECIMAL(18,2)      | Payment amount                                |
| currency        | NVARCHAR(10)       | Currency code                                 |
| payment_method  | NVARCHAR(30)       | Payment method (e.g., CreditCard)             |
| status          | NVARCHAR(30)       | PENDING|COMPLETED|FAILED                      |
| external_ref    | NVARCHAR(100)      | Mock gateway reference ID                     |
| failure_code    | NVARCHAR(50)       | Failure code if failed                        |
| failure_message | NVARCHAR(255)      | Failure message if failed                     |
| created_at      | DATETIME2          | Creation timestamp                            |
| updated_at      | DATETIME2          | Last update timestamp                         |

### Payment Outbox Table
| Column        | Type               | Description                                   |
|---------------|--------------------|-----------------------------------------------|
| id            | BIGINT PRIMARY KEY | Unique outbox event ID                        |
| payment_id    | BIGINT             | Associated payment                            |
| order_id      | BIGINT             | Associated order                              |
| event_type    | NVARCHAR(50)       | PaymentCompleted / PaymentFailed / OrderCompleted |
| payload       | NVARCHAR(MAX)      | Serialized event JSON                         |
| published     | BIT                | Published flag                                |
| created_at    | DATETIME2          | Event creation time                           |
| published_at  | DATETIME2          | Publish time                                  |

Indexes:
- UNIQUE(order_id) on Payments (idempotency for OrderCreated).
- INDEX on (published, created_at) for efficient outbox scanning.

## Mock Payment Gateway
The gateway is simulated with configurable parameters:
- SuccessRate (default 0.9)
- MinLatencyMs / MaxLatencyMs (random delay to emulate network)
- Deterministic mode (hash of order_id) for repeatable tests

Interface example:
`IPaymentGateway.ChargeAsync(PaymentRequest request, CancellationToken ct)` returning `PaymentResult` (success flag, external_ref, failure_code/message).

## Processing Logic (Payment Processor Service)
1. Consume `OrderCreated` (ensure deserialization & basic validation).
2. Check if a Payment already exists for `order_id` (idempotency). If yes and terminal, skip; if pending and no outbox event, re-drive completion logic.
3. Insert Payment (status=PENDING).
4. Invoke Mock Gateway (with retry for transient simulated failures if desired).
5. Update Payment status -> COMPLETED or FAILED.
6. Insert Payment Outbox row with corresponding event payload (same DB transaction as update).
7. Commit transaction, then commit Kafka offset.

## Outbox Publishing (Payment Outbox Publisher Service)
Loop steps:
1. Fetch batch of unpublished rows ordered by `created_at`.
2. Publish to Kafka (idempotent producer recommended).
3. Mark as published with `published_at` timestamp.
4. On publish failure: leave row untouched for retry; after N failures consider DLQ strategy.

## Idempotency & Exactly-Once Effect
- DB uniqueness on `order_id` prevents duplicate processing of the same order.
- Offsets are committed only after DB transaction success.
- Outbox ensures at-least-once event delivery; downstream consumers should be idempotent by `event_id`.
