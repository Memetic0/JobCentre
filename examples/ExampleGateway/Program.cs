using JobCentre.Gateway;
using JobCentre.Shared.Models;
using ExampleShared.Contracts;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add JobCentre Gateway client
var hubUrl = builder.Configuration.GetValue<string>("HUB_URL") ?? "http://localhost:5000";
builder.Services.AddHttpClient("JobCentreHub", client =>
{
    client.BaseAddress = new Uri(hubUrl);
});

builder.Services.AddSingleton<JobCentreGateway>();
builder.Services.AddHostedService<MD5JobSchedulerService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// ============================================================
// APPROACH 1: Shared Model Contracts
// ============================================================
app.MapPost("/api/hash-check", async (
    [FromBody] MD5HashMatcherRequest request,
    [FromServices] JobCentreGateway gateway) =>
{
    var response = await gateway.SubmitJobAsync<MD5HashMatcherRequest, MD5HashMatcherResponse>(
        request, JobPriority.Normal);
    return Results.Accepted($"/jobs/{response.JobId}", response);
})
.WithName("SubmitHashCheck");

// ============================================================
// APPROACH 2: Magic Strings
// ============================================================
app.MapPost("/api/reverse-string", async (
    [FromBody] ReverseStringRequest request,
    [FromServices] JobCentreGateway gateway) =>
{
    var jobRequest = new JobSubmissionRequest
    {
        FunctionName = "StringReverser",
        Parameters = new Dictionary<string, object>
        {
            ["text"] = request.Text,
            ["uppercase"] = request.Uppercase
        },
        Priority = JobPriority.Normal
    };

    var response = await gateway.SubmitJobAsync(jobRequest);
    return Results.Accepted($"/jobs/{response.JobId}", response);
})
.WithName("ReverseString");

// ============================================================
// APPROACH 3: Convention-based Descriptors
// ============================================================
app.MapPost("/api/count-words", async (
    [FromBody] CountWordsRequest request,
    [FromServices] JobCentreGateway gateway) =>
{
    var response = await gateway.SubmitJobAsync(
        ChannelRegistry.Text.WordCounter.Function,
        new Dictionary<string, object>
        {
            ["text"] = request.Text,
            ["countUnique"] = request.CountUnique
        },
        JobPriority.Normal);

    return Results.Accepted($"/jobs/{response.JobId}", response);
})
.WithName("CountWords");

// Job status endpoint
app.MapGet("/jobs/{jobId}", async (
    string jobId,
    [FromServices] JobCentreGateway gateway) =>
{
    var job = await gateway.GetJobStatusAsync(jobId);
    return job != null ? Results.Ok(job) : Results.NotFound();
})
.WithName("GetJobStatus");

app.Run();

// Request models
record ReverseStringRequest(string Text, bool Uppercase = false);
record CountWordsRequest(string Text, bool CountUnique = false);

/// <summary>
/// Background service that demonstrates all three approaches by submitting different job types
/// Rotates through: Approach 1 (MD5), Approach 2 (StringReverser), Approach 3 (WordCounter)
/// </summary>
class MD5JobSchedulerService(JobCentreGateway gateway, ILogger<MD5JobSchedulerService> logger) : BackgroundService
{
    private readonly JobCentreGateway _gateway = gateway;
    private readonly ILogger<MD5JobSchedulerService> _logger = logger;
    private static readonly string[] Words =
    [
        "alpha", "beta", "gamma", "delta", "epsilon", "zeta", "theta", "iota", "kappa", "lambda",
        "sigma", "omega", "phoenix", "dragon", "tiger", "eagle", "falcon", "cobra", "viper", "raven",
        "storm", "thunder", "lightning", "blaze", "frost", "shadow", "light", "dark", "silver", "golden",
        "crimson", "azure", "emerald", "sapphire", "ruby", "diamond", "crystal", "steel", "iron", "bronze",
        "titan", "atlas", "hercules", "achilles", "perseus", "orion", "sirius", "vega", "nova", "nebula",
        "quantum", "proton", "neutron", "photon", "electron", "plasma", "fusion", "reactor", "catalyst", "nexus"
    ];
    private int _jobCounter = 0;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Multi-Approach Job Scheduler starting...");

        // Wait a bit for services to be ready
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Rotate through all three approaches
                var approach = (_jobCounter % 3) + 1;

                switch (approach)
                {
                    case 1:
                        _logger.LogInformation("=== Submitting Approach 1 job (Shared Contract) ===");
                        await SubmitMD5Job();
                        break;
                    case 2:
                        _logger.LogInformation("=== Submitting Approach 2 job (Magic Strings) ===");
                        await SubmitStringReversalJob();
                        break;
                    case 3:
                        _logger.LogInformation("=== Submitting Approach 3 job (Descriptors) ===");
                        await SubmitWordCountJob();
                        break;
                }

                _jobCounter++;

                // Wait 10 seconds before next job
                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting job");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    // APPROACH 1: Shared Model Contract
    private async Task SubmitMD5Job()
    {
        // Generate random strings
        var stringCount = Random.Shared.Next(20, 51);
        var strings = new List<string>();

        for (int i = 0; i < stringCount; i++)
        {
            var wordCount = Random.Shared.Next(2, 5);
            var randomString = string.Join("-", Enumerable.Range(0, wordCount)
                .Select(_ => Words[Random.Shared.Next(Words.Length)]));
            strings.Add(randomString);
        }

        // 25% success rate
        string targetHash;
        if (Random.Shared.NextDouble() < 0.25)
        {
            var randomIndex = Random.Shared.Next(strings.Count);
            targetHash = ComputeMD5Hash(strings[randomIndex]);
            _logger.LogInformation("Creating SUCCESSFUL MD5 job (hash will be FOUND)");
        }
        else
        {
            targetHash = Guid.NewGuid().ToString("N");
            _logger.LogInformation("Creating FAILING MD5 job (hash will be NOT FOUND)");
        }

        // Use strongly-typed contract (Approach 1)
        var request = new MD5HashMatcherRequest
        {
            Strings = string.Join(":", strings),
            Hash = targetHash
        };

        var response = await _gateway.SubmitJobAsync<MD5HashMatcherRequest, MD5HashMatcherResponse>(
            request,
            JobPriority.Normal);

        _logger.LogInformation("Approach 1 job submitted: {JobId}", response.JobId);
    }

    // APPROACH 2: Magic Strings
    private async Task SubmitStringReversalJob()
    {
        // Generate random text
        var wordCount = Random.Shared.Next(3, 8);
        var text = string.Join(" ", Enumerable.Range(0, wordCount)
            .Select(_ => Words[Random.Shared.Next(Words.Length)]));

        var uppercase = Random.Shared.NextDouble() < 0.3;

        _logger.LogInformation("Reversing text: '{Text}' (uppercase: {Upper})", text, uppercase);

        // Use magic strings (Approach 2)
        var jobRequest = new JobSubmissionRequest
        {
            FunctionName = "StringReverser",
            Parameters = new Dictionary<string, object>
            {
                ["text"] = text,
                ["uppercase"] = uppercase
            },
            Priority = JobPriority.Normal
        };

        var response = await _gateway.SubmitJobAsync(jobRequest);

        _logger.LogInformation("Approach 2 job submitted: {JobId}", response.JobId);
    }

    // APPROACH 3: Convention-based Descriptors
    private async Task SubmitWordCountJob()
    {
        // Generate random text
        var sentenceCount = Random.Shared.Next(2, 5);
        var sentences = new List<string>();

        for (int i = 0; i < sentenceCount; i++)
        {
            var wordCount = Random.Shared.Next(5, 12);
            var sentence = string.Join(" ", Enumerable.Range(0, wordCount)
                .Select(_ => Words[Random.Shared.Next(Words.Length)]));
            sentences.Add(sentence);
        }

        var text = string.Join(". ", sentences) + ".";
        var countUnique = Random.Shared.NextDouble() < 0.5;

        _logger.LogInformation("Counting words in text (unique: {CountUnique})", countUnique);

        // Use descriptors (Approach 3)
        var response = await _gateway.SubmitJobAsync(
            ChannelRegistry.Text.WordCounter.Function,
            new Dictionary<string, object>
            {
                ["text"] = text,
                ["countUnique"] = countUnique
            },
            JobPriority.Normal);

        _logger.LogInformation("Approach 3 job submitted: {JobId}", response.JobId);
    }

    private static string ComputeMD5Hash(string input)
    {
        var inputBytes = Encoding.UTF8.GetBytes(input);
        var hashBytes = MD5.HashData(inputBytes);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }
}
