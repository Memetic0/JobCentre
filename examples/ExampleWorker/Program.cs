using JobCentre.Client;
using JobCentre.Shared.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using System.Text;

var builder = Host.CreateApplicationBuilder(args);

// Configure logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

// Configure JobCentre worker
var hubUrl = Environment.GetEnvironmentVariable("HUB_URL") ?? "http://localhost:5000/";
var serviceName = Environment.GetEnvironmentVariable("SERVICE_NAME") ?? "example-worker";

var options = new JobCentreOptions
{
    HubUrl = hubUrl,
    ServiceId = serviceName,
    ServiceName = "ExampleWorker",
    MaxConcurrency = 3
};

builder.Services.AddSingleton(options);
builder.Services.AddSingleton<JobCentreWorker>();
builder.Services.AddHostedService<WorkerService>();

var host = builder.Build();
await host.RunAsync();

/// <summary>
/// Background service that runs the JobCentre worker
/// </summary>
class WorkerService : BackgroundService
{
    private readonly JobCentreWorker _worker;
    private readonly ILogger<WorkerService> _logger;

    public WorkerService(JobCentreWorker worker, ILogger<WorkerService> logger)
    {
        _worker = worker;
        _logger = logger;

        // Register functions
        RegisterFunctions();
    }

    private void RegisterFunctions()
    {
        // MD5 Hash Matcher: Check if MD5 hash exists in colon-separated strings
        _worker.RegisterFunction("MD5HashMatcher", async (parameters) =>
        {
            var colonSeparatedStrings = parameters["strings"].ToString()!;
            var targetHash = parameters["hash"].ToString()!.ToLowerInvariant();

            _logger.LogInformation("Checking MD5 hash {Hash} against strings", targetHash);

            // Split by colon and check each string
            var strings = colonSeparatedStrings.Split(':', StringSplitOptions.RemoveEmptyEntries);
            bool found = false;
            string? matchedString = null;
            int matchedIndex = -1;

            // Simulate processing time
            await Task.Delay(Random.Shared.Next(100, 500));

            for (int i = 0; i < strings.Length; i++)
            {
                var str = strings[i];
                var hash = ComputeMD5Hash(str);
                
                if (hash.Equals(targetHash, StringComparison.OrdinalIgnoreCase))
                {
                    found = true;
                    matchedString = str;
                    matchedIndex = i;
                    break;
                }
            }

            _logger.LogInformation("Hash {Hash} {Result} (checked {Count} strings)", 
                targetHash, 
                found ? $"FOUND at index {matchedIndex}" : "NOT FOUND",
                strings.Length);

            return new
            {
                success = true,
                hashFound = found,
                targetHash = targetHash,
                matchedString = matchedString,
                matchedIndex = matchedIndex,
                totalStringsChecked = strings.Length,
                checkedAt = DateTime.UtcNow
            };
        },
        outputChannel: "hash_check_results",
        requiredParams: new[] { "strings", "hash" });
    }

    private static string ComputeMD5Hash(string input)
    {
        var inputBytes = Encoding.UTF8.GetBytes(input);
        var hashBytes = MD5.HashData(inputBytes);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ExampleWorker starting...");

        try
        {
            await _worker.StartAsync(stoppingToken);

            // Keep running until cancellation
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("ExampleWorker stopping...");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ExampleWorker encountered an error");
        }
        finally
        {
            await _worker.StopAsync();
        }
    }
}
