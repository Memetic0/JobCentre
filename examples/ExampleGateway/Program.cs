using ExampleGateway.Services;
using JobCentre.Shared.Models;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add JobCentre client for submitting jobs
var hubUrl = builder.Configuration.GetValue<string>("HUB_URL") ?? "http://localhost:5000";
builder.Services.AddHttpClient("JobCentreHub", client =>
{
    client.BaseAddress = new Uri(hubUrl);
});

builder.Services.AddSingleton<JobSubmissionService>();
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

// Example endpoints
app.MapPost("/orders", async (
    [FromBody] CreateOrderRequest request,
    [FromServices] JobSubmissionService jobService) =>
{
    var jobRequest = new JobSubmissionRequest
    {
        FunctionName = "ProcessOrder",
        Parameters = new Dictionary<string, object>
        {
            ["orderId"] = request.OrderId,
            ["customerId"] = request.CustomerId,
            ["priority"] = request.Priority ?? "normal"
        },
        Priority = request.Priority switch
        {
            "high" => JobPriority.High,
            "low" => JobPriority.Low,
            _ => JobPriority.Normal
        }
    };

    var response = await jobService.SubmitJobAsync(jobRequest);
    
    return Results.Accepted($"/jobs/{response.JobId}", response);
})
.WithName("CreateOrder");

app.MapPost("/emails", async (
    [FromBody] SendEmailRequest request,
    [FromServices] JobSubmissionService jobService) =>
{
    var jobRequest = new JobSubmissionRequest
    {
        FunctionName = "SendEmail",
        Parameters = new Dictionary<string, object>
        {
            ["to"] = request.To,
            ["subject"] = request.Subject,
            ["body"] = request.Body ?? ""
        },
        Priority = JobPriority.Normal
    };

    var response = await jobService.SubmitJobAsync(jobRequest);
    
    return Results.Accepted($"/jobs/{response.JobId}", response);
})
.WithName("SendEmail");

app.MapGet("/jobs/{jobId}", async (
    string jobId,
    [FromServices] JobSubmissionService jobService) =>
{
    var job = await jobService.GetJobStatusAsync(jobId);
    return job != null ? Results.Ok(job) : Results.NotFound();
})
.WithName("GetJobStatus");

app.Run();

// Request models
record CreateOrderRequest(string OrderId, string CustomerId, string? Priority);
record SendEmailRequest(string To, string Subject, string? Body);

/// <summary>
/// Background service that submits MD5 hash matching jobs every 30 seconds
/// </summary>
class MD5JobSchedulerService : BackgroundService
{
    private readonly JobSubmissionService _jobService;
    private readonly ILogger<MD5JobSchedulerService> _logger;
    private static readonly string[] Words = new[]
    {
        "alpha", "beta", "gamma", "delta", "epsilon", "zeta", "theta", "iota", "kappa", "lambda",
        "sigma", "omega", "phoenix", "dragon", "tiger", "eagle", "falcon", "cobra", "viper", "raven",
        "storm", "thunder", "lightning", "blaze", "frost", "shadow", "light", "dark", "silver", "golden",
        "crimson", "azure", "emerald", "sapphire", "ruby", "diamond", "crystal", "steel", "iron", "bronze",
        "titan", "atlas", "hercules", "achilles", "perseus", "orion", "sirius", "vega", "nova", "nebula",
        "quantum", "proton", "neutron", "photon", "electron", "plasma", "fusion", "reactor", "catalyst", "nexus"
    };

    public MD5JobSchedulerService(JobSubmissionService jobService, ILogger<MD5JobSchedulerService> logger)
    {
        _jobService = jobService;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("MD5 Job Scheduler starting...");

        // Wait a bit for services to be ready
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Submit 2-5 jobs
                var jobCount = Random.Shared.Next(2, 6);
                _logger.LogInformation("Submitting {Count} MD5 hash matching jobs", jobCount);

                for (int i = 0; i < jobCount; i++)
                {
                    await SubmitMD5Job(i + 1);
                }

                // Wait 30 seconds before next batch
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting MD5 jobs");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task SubmitMD5Job(int jobNumber)
    {
        // 25% success rate
        bool shouldSucceed = Random.Shared.NextDouble() < 0.25;

        // Generate 20-50 random strings
        var stringCount = Random.Shared.Next(20, 51);
        var strings = new List<string>();

        for (int i = 0; i < stringCount; i++)
        {
            // Generate random string from words
            var wordCount = Random.Shared.Next(2, 5);
            var randomString = string.Join("-", Enumerable.Range(0, wordCount)
                .Select(_ => Words[Random.Shared.Next(Words.Length)]));
            strings.Add(randomString);
        }

        string targetHash;
        string? matchedString = null;

        if (shouldSucceed)
        {
            // Pick a random string from the list and compute its hash
            var randomIndex = Random.Shared.Next(strings.Count);
            matchedString = strings[randomIndex];
            targetHash = ComputeMD5Hash(matchedString);
            _logger.LogInformation("Job #{JobNum}: Creating SUCCESSFUL job (hash of '{String}' at index {Index})", 
                jobNumber, matchedString, randomIndex);
        }
        else
        {
            // Generate a random hash that won't match any string
            targetHash = Guid.NewGuid().ToString("N");
            _logger.LogInformation("Job #{JobNum}: Creating FAILING job (random hash: {Hash})", 
                jobNumber, targetHash);
        }

        // Join strings with colons
        var colonSeparatedStrings = string.Join(":", strings);

        var jobRequest = new JobSubmissionRequest
        {
            FunctionName = "MD5HashMatcher",
            Parameters = new Dictionary<string, object>
            {
                ["strings"] = colonSeparatedStrings,
                ["hash"] = targetHash
            },
            Priority = JobPriority.Normal
        };

        var response = await _jobService.SubmitJobAsync(jobRequest);
        _logger.LogInformation("Job #{JobNum} submitted: {JobId} (strings: {Count}, expected: {Result})", 
            jobNumber, 
            response.JobId, 
            stringCount,
            shouldSucceed ? "FOUND" : "NOT FOUND");
    }

    private static string ComputeMD5Hash(string input)
    {
        var inputBytes = Encoding.UTF8.GetBytes(input);
        var hashBytes = MD5.HashData(inputBytes);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }
}
