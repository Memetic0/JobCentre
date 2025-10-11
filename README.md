# JobCentre

A distributed job orchestration system for .NET microservices. Pure SignalR communication, no message brokers required.

## Features

- **Three Contract Approaches**: Choose between shared models (MediatR-style), magic strings, or convention-based descriptors
- **Event-Driven Architecture**: Reactive job dispatch system with channel-based notifications
- **SignalR Communication**: Real-time bidirectional communication between hub and workers
- **Load Balancing**: Intelligent job routing based on worker capacity and function availability
- **Job Management**: Complete job lifecycle with status tracking, retries, and error handling
- **Client Libraries**: Worker SDK (`JobCentre.Client`) and Gateway SDK (`JobCentre.Gateway`)
- **Web Dashboard**: Brutalist dark UI for monitoring services, jobs, and system health
- **Docker Ready**: Multi-stage builds with integrated UI compilation

## Architecture

```
┌─────────────┐
│   Gateway   │  HTTP API for job submission
│             │  (uses JobCentre.Gateway library)
└──────┬──────┘
       │
       ▼
┌─────────────┐
│     Hub     │  Central orchestration + Web UI
│  Port 5000  │  Event-driven job dispatcher
└─────────────┘
       ▲
       │ SignalR (real-time bidirectional)
       ▼
┌─────────────┐
│   Workers   │  Process jobs, return results via channels
│             │  (uses JobCentre.Client library)
└─────────────┘
```

## Contract Approaches

JobCentre supports **three coexisting approaches** for defining worker-gateway contracts:

### Approach 1: Shared Model Contracts (MediatR-style)
**Best for**: Projects with shared libraries, maximum type safety

```csharp
// Shared library contract
public class ProcessDataRequest : IJobRequest<ProcessDataResponse>
{
    public string FunctionName => "ProcessData";
    public string ChannelName => "data_results";
    public string Data { get; set; }
}

// Worker registration
worker.RegisterFunction<ProcessDataRequest, ProcessDataResponse>(async (request) => {
    return new ProcessDataResponse { Result = request.Data.ToUpper() };
});

// Gateway submission
var response = await gateway.SubmitJobAsync<ProcessDataRequest, ProcessDataResponse>(request);
```

### Approach 2: Magic Strings (Simple & Flexible)
**Best for**: Legacy systems, rapid prototyping, no shared dependencies

```csharp
// Worker registration
worker.RegisterFunction("ProcessData", async (parameters) => {
    var data = parameters["data"].ToString();
    return new { result = data.ToUpper() };
}, outputChannel: "data_results", requiredParams: new[] { "data" });

// Gateway submission
var request = new JobSubmissionRequest {
    FunctionName = "ProcessData",
    Parameters = new Dictionary<string, object> { ["data"] = "hello" }
};
```

### Approach 3: Convention-based Descriptors
**Best for**: No shared library, but want compile-time safety and refactoring support

```csharp
// Both projects copy the same descriptor pattern
var function = FunctionDescriptor.Create("Data", "Processor");
var channel = ChannelDescriptor.FromDomainAndFunction("data", "processor");

// Worker registration
worker.RegisterFunction(function, async (parameters) => {
    return new { result = parameters["data"].ToString().ToUpper() };
}, channel, requiredParams: new[] { "data" });

// Gateway submission
var response = await gateway.SubmitJobAsync(function, parameters);
```

## Quick Start with Docker

Run the complete demo system (Hub + Worker + Gateway):

```bash
docker-compose -f docker-compose.demo.yml up --build
```

This starts:
- **Hub** at http://localhost:5000 (includes Web UI)
- **ExampleWorker** processing jobs using all three contract approaches:
  - MD5HashMatcher (Approach 1: Shared contracts)
  - StringReverser (Approach 2: Magic strings)
  - WordCounter (Approach 3: Convention-based descriptors)
- **ExampleGateway** submitting jobs via REST API, rotating through all three approaches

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

Workers can register functions using any of the three approaches:

```csharp
using JobCentre.Client;
using JobCentre.Shared.Configuration;
using JobCentre.Shared.Contracts;

var options = new JobCentreOptions
{
    HubUrl = "http://localhost:5000/jobcentrehub",
    ServiceId = "my-worker",
    ServiceName = "MyWorker",
    MaxConcurrency = 5
};

var worker = new JobCentreWorker(options);

// Approach 1: Strongly-typed (requires shared contract)
worker.RegisterFunction<ProcessDataRequest, ProcessDataResponse>(async (request) => {
    return new ProcessDataResponse { Result = request.Data.ToUpper() };
});

// Approach 2: Magic strings (simple and flexible)
worker.RegisterFunction("ProcessData", async (parameters) => {
    var input = parameters["data"].ToString();
    return new { success = true, result = input.ToUpper() };
}, outputChannel: "results", requiredParams: new[] { "data" });

// Approach 3: Convention-based descriptors
var function = FunctionDescriptor.Create("Data", "Processor");
var channel = ChannelDescriptor.FromDomainAndFunction("data", "processor");
worker.RegisterFunction(function, async (parameters) => {
    return new { result = parameters["data"].ToString().ToUpper() };
}, channel, requiredParams: new[] { "data" });

await worker.StartAsync();
await Task.Delay(Timeout.Infinite);
```

### 4. Create a Gateway

Use the **JobCentre.Gateway** library to submit jobs from your API:

```csharp
using JobCentre.Gateway;
using JobCentre.Shared.Models;

var builder = WebApplication.CreateBuilder(args);

// Register Gateway client
builder.Services.AddHttpClient("JobCentreHub", client => {
    client.BaseAddress = new Uri("http://localhost:5000");
});
builder.Services.AddSingleton<JobCentreGateway>();

var app = builder.Build();

// Approach 1: Strongly-typed submission
app.MapPost("/api/process", async (
    [FromBody] ProcessDataRequest request,
    [FromServices] JobCentreGateway gateway) =>
{
    var response = await gateway.SubmitJobAsync<ProcessDataRequest, ProcessDataResponse>(
        request, JobPriority.Normal);
    return Results.Accepted($"/jobs/{response.JobId}", response);
});

// Approach 2 & 3: Also available via extension methods
app.Run();
```

### 5. Submit Jobs via API

```bash
curl -X POST http://localhost:5000/api/jobs/submit \
  -H "Content-Type: application/json" \
  -d '{
    "functionName": "ProcessData",
    "parameters": { "data": "hello world" },
    "priority": 1
  }'
```

### 6. Subscribe to Results (Optional)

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
│   ├── JobCentre.Gateway/          # Gateway client library (job submission)
│   ├── JobCentre.Shared/           # Shared models, contracts, and constants
│   │   └── Contracts/              # IJobRequest, descriptors, validator
│   └── JobCentre.UI/               # React dashboard (TypeScript + Vite)
├── examples/
│   ├── ExampleShared/              # Example-specific contracts (Approach 1)
│   │   └── Contracts/              # MD5HashContracts, ChannelRegistry
│   ├── ExampleWorker/              # Demo worker (all 3 approaches)
│   │   └── Approaches:             # MD5Matcher, StringReverser, WordCounter
│   └── ExampleGateway/             # Demo gateway (all 3 approaches)
│       └── Endpoints:              # /hash-check, /reverse-string, /count-words
├── tests/
│   ├── JobCentre.Hub.Tests/        # 99 tests, 74.4% coverage
│   └── JobCentre.Client.Tests/     # 39 tests
├── docker-compose.demo.yml         # Complete demo environment
├── DOCKER.md                       # Docker deployment guide
└── IMPROVEMENTS.md                 # Roadmap and planned features
```

## Libraries

### JobCentre.Client (Worker SDK)
Worker library for implementing job processors:
- `JobCentreWorker` - Main worker class
- `RegisterFunction<TRequest, TResponse>()` - Strongly-typed registration (Approach 1)
- `RegisterFunction(FunctionDescriptor, ...)` - Convention-based (Approach 3)
- `RegisterFunction(string, ...)` - Magic strings (Approach 2)
- Automatic reconnection and job acknowledgment

### JobCentre.Gateway (Gateway SDK)
Client library for submitting jobs from APIs:
- `JobCentreGateway` - Main gateway client
- `SubmitJobAsync<TRequest, TResponse>()` - Strongly-typed submission (Approach 1)
- `SubmitJobAsync(FunctionDescriptor, ...)` - Convention-based (Approach 3)
- `SubmitJobAsync(JobSubmissionRequest)` - Manual submission (Approach 2)
- `GetJobStatusAsync()` - Query job status
- `GetJobHistoryAsync()` - Get all jobs

### JobCentre.Shared (Common Types)
Shared models and contracts:
- `IJobRequest<TResponse>` - Interface for strongly-typed contracts
- `FunctionDescriptor` - Convention-based function identifiers
- `ChannelDescriptor` - Convention-based channel identifiers
- `ContractValidator` - Startup validation for descriptor matches
- `Job`, `JobSubmissionRequest`, etc. - Core DTOs

## Key Hub Components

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
