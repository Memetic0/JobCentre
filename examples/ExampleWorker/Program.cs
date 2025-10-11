using JobCentre.Client;
using JobCentre.Shared.Configuration;
using JobCentre.Shared.Contracts;
using ExampleShared.Contracts;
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
        // ============================================================
        // APPROACH 1: Shared Model Contracts (MediatR-style)
        // ============================================================
        // MD5 Hash Matcher using strongly-typed contract
        _worker.RegisterFunction<MD5HashMatcherRequest, MD5HashMatcherResponse>(
            async (request) =>
            {
                _logger.LogInformation("[Approach 1] Checking MD5 hash {Hash} against strings", request.Hash);

                // Split by colon and check each string
                var strings = request.Strings.Split(':', StringSplitOptions.RemoveEmptyEntries);
                bool found = false;
                string? matchedString = null;
                int matchedIndex = -1;

                // Simulate processing time
                await Task.Delay(Random.Shared.Next(100, 500));

                for (int i = 0; i < strings.Length; i++)
                {
                    var str = strings[i];
                    var hash = ComputeMD5Hash(str);

                    if (hash.Equals(request.Hash, StringComparison.OrdinalIgnoreCase))
                    {
                        found = true;
                        matchedString = str;
                        matchedIndex = i;
                        break;
                    }
                }

                _logger.LogInformation("[Approach 1] Hash {Hash} {Result}",
                    request.Hash,
                    found ? $"FOUND at index {matchedIndex}" : "NOT FOUND");

                return new MD5HashMatcherResponse
                {
                    Success = true,
                    HashFound = found,
                    TargetHash = request.Hash,
                    MatchedString = matchedString,
                    MatchedIndex = matchedIndex,
                    TotalStringsChecked = strings.Length,
                    CheckedAt = DateTime.UtcNow
                };
            });

        // ============================================================
        // APPROACH 2: Magic Strings (Simple and flexible)
        // ============================================================
        // String Reverser: Reverses input text with optional case transformation
        _worker.RegisterFunction(
            functionName: "StringReverser",
            handler: async (parameters) =>
            {
                var text = parameters["text"].ToString()!;
                var uppercase = parameters.ContainsKey("uppercase") &&
                               bool.Parse(parameters["uppercase"].ToString()!);

                _logger.LogInformation("[Approach 2] Reversing text: '{Text}' (uppercase: {Upper})",
                    text.Substring(0, Math.Min(20, text.Length)), uppercase);

                // Simulate processing time
                await Task.Delay(Random.Shared.Next(50, 200));

                var reversed = new string(text.Reverse().ToArray());
                if (uppercase)
                {
                    reversed = reversed.ToUpperInvariant();
                }

                _logger.LogInformation("[Approach 2] Reversed result: '{Result}'",
                    reversed.Substring(0, Math.Min(20, reversed.Length)));

                return new
                {
                    success = true,
                    originalText = text,
                    reversedText = reversed,
                    length = text.Length,
                    uppercase = uppercase,
                    processedAt = DateTime.UtcNow
                };
            },
            outputChannel: "string_reversal_results",
            requiredParams: new[] { "text" },
            optionalParams: new[] { "uppercase" });

        // ============================================================
        // APPROACH 3: Convention-based Descriptors
        // ============================================================
        // Word Counter: Counts words and characters in text
        var wordCounterFunction = FunctionDescriptor.Create("Text", "WordCounter");
        var wordCounterChannel = ChannelDescriptor.FromDomainAndFunction("text", "word_counter");

        _worker.RegisterFunction(
            functionDescriptor: wordCounterFunction,
            handler: async (parameters) =>
            {
                var text = parameters["text"].ToString()!;
                var countUnique = parameters.ContainsKey("countUnique") &&
                                 bool.Parse(parameters["countUnique"].ToString()!);

                _logger.LogInformation("[Approach 3] Counting words in text (unique: {CountUnique})", countUnique);

                // Simulate processing time
                await Task.Delay(Random.Shared.Next(50, 200));

                var words = text.Split(new[] { ' ', '\t', '\n', '\r', '.', ',', '!', '?' },
                                      StringSplitOptions.RemoveEmptyEntries);
                var wordCount = words.Length;
                var uniqueCount = words.Distinct(StringComparer.OrdinalIgnoreCase).Count();
                var charCount = text.Length;
                var charCountNoSpaces = text.Count(c => !char.IsWhiteSpace(c));

                _logger.LogInformation("[Approach 3] Word count: {Words} (unique: {Unique})",
                    wordCount, uniqueCount);

                return new
                {
                    success = true,
                    wordCount = wordCount,
                    uniqueWordCount = uniqueCount,
                    characterCount = charCount,
                    characterCountNoSpaces = charCountNoSpaces,
                    averageWordLength = wordCount > 0 ? charCountNoSpaces / (double)wordCount : 0,
                    processedAt = DateTime.UtcNow
                };
            },
            channelDescriptor: wordCounterChannel,
            requiredParams: new[] { "text" },
            optionalParams: new[] { "countUnique" });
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
