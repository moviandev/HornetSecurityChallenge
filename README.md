# 🐝 Hornet Hash Processor

A high-performance, distributed hash generation and processing system built with .NET 10, MariaDB, and RabbitMQ.

## 📑 Project Overview

This system handles a high-volume workload (40,000 hashes) while strictly adhering to resource constraints. It follows a decoupled architecture where an API (Producer) delegates work to a Worker Processor (Consumer) via a message broker.

## 🧠 System Architecture & Design

### 1. Concurrency Control (The "4-Thread" Guard)

The challenge required processing to be limited to 4 threads.

- **Implementation:** I implemented a `SemaphoreSlim(4)` within the `HashMessageHandler`.
- **Why?** Unlike RabbitMQ's prefetch, which only limits messages in the network buffer, the Semaphore provides a hard boundary within the application memory, ensuring the 4-thread constraint is respected regardless of infrastructure scaling.

### 2. Atomic Persistence (Race Condition Prevention)

With multiple threads writing to the same aggregate table (`DailyHashCounts`), standard EF Core updates would cause "Lost Updates."

- **Implementation:** I utilized a native MariaDB `INSERT ... ON DUPLICATE KEY UPDATE` statement.
- **Why?** This shifts the atomicity to the database engine. It is faster than distributed locks and guarantees 100% accuracy for the final counts.

### 3. Fault Tolerance & Resilience

- **Dead Letter Exchange (DLX):** Failed messages are routed to a `hashes_queue_error` for inspection.
- **Transactions:** The repository uses `IDbContextTransaction` to ensure that a `HashRecord` is only saved if the DailyHashCount is successfully incremented.

## ⚙️ Configuration & Environment

The application uses environment variables. A `.env.example` file is included in the root.

| Variable | Description    |
|-------------|-------------|
| `DB_PASSWORD`    | Root password for the database.     |
| `DB_USER`     | User for the database.    |
| `DB_NAME`     | Name for the database.    |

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
3. Start the services: `dotnet run --project src/Hornet.Api and dotnet run --project src/Hornet.Processor`

## 🧪 Testing Suite

I implemented a comprehensive testing strategy.

- **Unit Tests:** Validates SHA1 logic and Service/Handler mapping.
- **Integration Tests:** Uses **Testcontainers** to spin up a real MariaDB instance to verify the atomic SQL syntax and transaction rollbacks.

```bash
# Run all tests
dotnet test
```

## 🔐 API Reference

| Method | Endpoint | Description |
|-------------|-------------|-------------|
| `POST`     | `/Hashes`    | Queues the generation of 40,000 SHA1 hashes.     |
| `GET`     | `/Hashes`     | Retrieves the daily aggregate counts.     |


## 🙏 Final Thoughts

This solution demonstrates a production-ready approach to asynchronous processing. By prioritizing thread safety, database atomicity, and infrastructure-as-code, the system is prepared to handle high-load scenarios efficiently.