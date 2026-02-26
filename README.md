# 🐝 Hornet Hash Processor

A high-performance, distributed hash generation and processing system built with .NET 10, MariaDB, and RabbitMQ.

## 📑 Project Overview

This system handles a high-volume workload (40,000 hashes) while strictly adhering to resource constraints. It follows a decoupled architecture where an API (Producer) delegates work to a Worker Processor (Consumer) via a message broker.

## 🧠 System Architecture & Design

### 1. Parallel Processing with 4 Dedicated Threads

The challenge required processing to be limited to 4 concurrent threads.

- **Implementation:** The `RabbitMqConsumer` uses a .NET `Channel<T>` as an internal work queue, with 4 dedicated worker tasks created via `Task.Factory.StartNew` with `TaskCreationOptions.LongRunning`. This instructs the .NET thread pool to allocate a dedicated OS thread per worker rather than borrowing from the shared pool.
- **Why `Channel<T>` over `SemaphoreSlim`?** A semaphore limits concurrency but still relies on the RabbitMQ callback thread to do the work, which can cause ack/nack race conditions on the shared channel. The `Channel<T>` pattern fully decouples message reception from processing: the RabbitMQ callback simply enqueues the message, and each of the 4 workers independently dequeues, processes, and acknowledges — eliminating shared state contention entirely.
- **Back-pressure:** `BasicQos(prefetchCount: 4)` ensures RabbitMQ only delivers 4 unacknowledged messages at a time, naturally matching the number of workers so no message sits waiting in memory.

### 2. Atomic Persistence (Race Condition Prevention)

With 4 threads writing concurrently to the same aggregate table (`DailyHashCounts`), standard EF Core updates would cause lost updates.

- **Implementation:** A native MariaDB `INSERT ... ON DUPLICATE KEY UPDATE` statement handles the upsert atomically at the database engine level.
- **Why?** This is faster than application-level locks and guarantees 100% accuracy for the final counts regardless of concurrency.

### 3. Fault Tolerance & Resilience

- **Dead Letter Exchange (DLX):** Failed messages are routed to `hashes_queue_error` for inspection rather than being silently dropped or infinitely requeued.
- **Transactions:** The repository wraps each `HashRecord` insert and `DailyHashCounts` upsert in a single `IDbContextTransaction`, ensuring the aggregate is only incremented if the record is persisted successfully.

## ⚙️ Configuration & Environment

The application uses environment variables. A `.env.example` file is included in the root.

| Variable | Description |
|---|---|
| `DB_PASSWORD` | Root password for the database. |
| `DB_USER` | User for the database. |
| `DB_NAME` | Name for the database. |

## 🚀 Getting Started

### 1. Running with Docker (Recommended)
```bash
# Setup environment
cp .env.example .env

# Start the stack
docker compose up --build
```

- **API Documentation:** `http://localhost:5001/scalar`
- **RabbitMQ Dashboard:** `http://localhost:15672` (guest/guest)

### 2. Running Locally (Development)

1. Ensure MariaDB and RabbitMQ are running on `localhost`.
2. Apply migrations: `dotnet ef database update --project src/Hornet.Infrastructure --startup-project src/Hornet.Api`
3. Start the services: `dotnet run --project src/Hornet.Api` and `dotnet run --project src/Hornet.Processor`

## 🧪 Testing Suite

- **Unit Tests:** Validates hash generation, service logic, and DTO mapping.
- **Integration Tests:** Uses **Testcontainers** to spin up a real MariaDB instance and verify the atomic SQL upsert and transaction rollback behaviour.
```bash
dotnet test
```

## 🔐 API Reference

| Method | Endpoint | Description |
|---|---|---|
| `POST` | `/hashes` | Generates and queues 40,000 SHA1 hashes. |
| `GET` | `/hashes` | Returns daily aggregate hash counts. |

## 🙏 Final Thoughts

This solution demonstrates a production-ready approach to asynchronous distributed processing. By combining dedicated worker threads, database-level atomicity, and infrastructure-as-code, the system handles high-load scenarios reliably and efficiently.