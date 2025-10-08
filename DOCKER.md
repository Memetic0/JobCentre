# JobCentre Docker Demo

This guide explains how to run the complete JobCentre demo system using Docker Compose.

## Prerequisites

- Docker Desktop for Windows
- Docker Compose (included with Docker Desktop)

## Quick Start

From the repository root directory, run:

```powershell
docker-compose -f docker-compose.demo.yml up --build
```

This will:
1. Build the Hub, Worker, and Gateway images
2. Start all services with proper networking
3. Wait for the Hub to be healthy before starting Worker and Gateway

## Services

### JobCentre Hub (Port 5000)
- Main coordination hub
- Web UI available at: http://localhost:5000
- SignalR endpoint: http://localhost:5000/jobcentrehub
- Health check: http://localhost:5000/health

### ExampleWorker
- Connects to Hub automatically
- Registers `MD5HashMatcher` function
- Processes hash matching jobs

### ExampleGateway (Port 5001)
- Submits 2-5 jobs every 30 seconds
- 25% success rate (hash will be found)
- 75% failure rate (hash will not be found)
- Swagger UI: http://localhost:5001/swagger

## Monitoring

1. **Web UI**: Open http://localhost:5000 in your browser
   - Dashboard: System statistics
   - Services: View registered workers
   - Jobs: Monitor job history and status
   - Channels: View message channels

2. **Container Logs**:
   ```powershell
   # View all logs
   docker-compose -f docker-compose.demo.yml logs -f
   
   # View specific service
   docker-compose -f docker-compose.demo.yml logs -f hub
   docker-compose -f docker-compose.demo.yml logs -f worker
   docker-compose -f docker-compose.demo.yml logs -f gateway
   ```

## Stopping the Demo

```powershell
# Stop all services
docker-compose -f docker-compose.demo.yml down

# Stop and remove volumes
docker-compose -f docker-compose.demo.yml down -v
```

## Scaling Workers

You can run multiple workers in the demo:

```powershell
docker-compose -f docker-compose.demo.yml up --build --scale worker=3
```

## Troubleshooting

### Services won't start
- Check that ports 5000 and 5001 are not in use
- Ensure Docker Desktop is running

### Worker can't connect to Hub
- Check Hub health: http://localhost:5000/health
- View Hub logs: `docker-compose -f docker-compose.demo.yml logs hub`

### No jobs being processed
- Verify Worker is connected in the Services tab
- Check Worker logs: `docker-compose -f docker-compose.demo.yml logs worker`
- Verify Gateway is submitting jobs: `docker-compose -f docker-compose.demo.yml logs gateway`

## Configuration

Services use environment variables for configuration:

### Hub
- `ASPNETCORE_ENVIRONMENT`: Development/Production
- `ASPNETCORE_URLS`: http://+:5000

### Worker
- `HUB_URL`: http://hub:5000/jobcentrehub
- `SERVICE_NAME`: example-worker

### Gateway
- `ASPNETCORE_ENVIRONMENT`: Development/Production
- `ASPNETCORE_URLS`: http://+:5001
- `HUB_URL`: http://hub:5000

## Development

To rebuild after code changes:

```powershell
docker-compose -f docker-compose.demo.yml up --build
```

Or rebuild specific service:

```powershell
docker-compose -f docker-compose.demo.yml build hub
docker-compose -f docker-compose.demo.yml up hub
```
