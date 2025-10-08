# JobCentre

A distributed job orchestration system for .NET microservices. Pure SignalR communication, no message brokers required.

## Features

- **Event-Driven Architecture**: Reactive job dispatch system with channel-based notifications
- **SignalR Communication**: Real-time bidirectional communication between hub and workers
- **Load Balancing**: Intelligent job routing based on worker capacity and function availability
- **Job Management**: Complete job lifecycle with status tracking, retries, and error handling
- **Web Dashboard**: Brutalist dark UI for monitoring services, jobs, and system health
- **Docker Ready**: Multi-stage builds with integrated UI compilation

## Architecture (Example)

```
┌─────────────┐
│   Gateway   │  HTTP API for job submission
└──────┬──────┘
       │
       ▼
┌─────────────┐
│     Hub     │  Central orchestration + Web UI
│  Port 5000  │  Event-driven job dispatcher
└─────────────┘
       ▲
       │ SignalR
       ▼
┌─────────────┐
│   Workers   │  Process jobs, return results
└─────────────┘
```

## Quick Start with Docker

Run the complete demo system (Hub + Worker + Gateway):

```bash
docker-compose -f docker-compose.demo.yml up --build
```

This starts:
- **Hub** at http://localhost:5000 (includes Web UI)
- **ExampleWorker** connected and processing MD5 hash matching jobs
- **ExampleGateway** submitting 2-5 jobs every 30 seconds

Access the dashboard at http://localhost:5000

## Local Development

### 1. Start the Hub

```bash
cd src/JobCentre.Hub
dotnet run
```

Hub starts on `http://localhost:5000`

### 2. Build and Run UI (Development)

```bash
cd src/JobCentre.UI
npm install
npm run build #or npm run build:dev for dev mode
```

UI builds to `../JobCentre.Hub/wwwroot/`

### 3. Create a Worker

```csharp
using JobCentre.Client;
using JobCentre.Shared.Configuration;

var options = new JobCentreOptions
{
    HubUrl = "http://localhost:5000/jobcentrehub",
    ServiceId = "my-worker",
    ServiceName = "MyWorker",
    MaxConcurrency = 5
};

var worker = new JobCentreWorker(options);

worker.RegisterFunction("ProcessData", async (parameters) =>
{
    var input = parameters["data"].ToString();
    await Task.Delay(100); // Simulate work
    return new { success = true, result = input.ToUpper() };
},
outputChannel: "results",
requiredParams: new[] { "data" });

await worker.StartAsync();
await Task.Delay(Timeout.Infinite);
```

### 4. Submit Jobs via API

```bash
curl -X POST http://localhost:5000/api/jobs/submit \
  -H "Content-Type: application/json" \
  -d '{
    "functionName": "ProcessData",
    "parameters": { "data": "hello world" },
    "priority": 1
  }'
```

### 5. Subscribe to Results (Optional)

Gateway services can subscribe to output channels:

```csharp
var client = new HubConnectionBuilder()
    .WithUrl("http://localhost:5000/jobcentrehub")
    .Build();

await client.StartAsync();

await client.InvokeAsync("SubscribeToChannel", "results");

client.On<string, object>("OnChannelMessage", (channel, message) =>
{
    Console.WriteLine($"Result from {channel}: {message}");
});
```

## Project Structure

```
JobCentre/
├── src/
│   ├── JobCentre.Hub/              # Central orchestration hub (ASP.NET Core)
│   │   ├── Hubs/                   # SignalR hub implementation
│   │   ├── Services/               # Core services (routing, queuing, dispatching)
│   │   ├── Controllers/            # REST API endpoints
│   │   └── wwwroot/                # Built React UI
│   ├── JobCentre.Client/           # Worker SDK library
│   ├── JobCentre.Shared/           # Shared models and constants
│   └── JobCentre.UI/               # React dashboard (TypeScript + Vite)
├── examples/
│   ├── ExampleWorker/              # MD5 hash matcher worker
│   └── ExampleGateway/             # Job submission gateway
├── tests/
│   ├── JobCentre.Hub.Tests/        # 138 tests, 74.4% coverage
│   └── JobCentre.Client.Tests/
├── docker-compose.demo.yml         # Complete demo environment
└── DOCKER.md                       # Docker deployment guide
```

## Key Components

- **JobDispatcherService**: Event-driven job assignment system
- **RouterEngine**: Load-balanced routing with least-connections algorithm
- **JobQueueManager**: Function-based job queue with status filtering
- **ConnectionManager**: Worker connection and instance tracking
- **LockManager**: Atomic job locking for exactly-once processing
- **ChannelManager**: Pub/sub messaging for job results

## Testing

```bash
cd tests/JobCentre.Hub.Tests
dotnet test
```

**Coverage**: 138 passing tests, 74.4% Hub coverage
- 100%: ChannelManager, ConnectionManager, LoadBalancer
- 98.8%: JobQueueManager

## Requirements

- .NET 9.0 SDK or later
- Node.js 22+ (for UI development)
- Docker Desktop (for containerized deployment)

## Documentation

- [DOCKER.md](./DOCKER.md) - Docker deployment guide

## License

MIT
