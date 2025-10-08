using JobCentre.Hub.Hubs;
using JobCentre.Hub.Services;
using JobCentre.Hub.Services.Interfaces;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// SignalR
builder.Services.AddSignalR();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// JobCentre Services (Singletons for in-memory state)
builder.Services.AddSingleton<IRegistryService, RegistryService>();
builder.Services.AddSingleton<JobQueueManager>();
builder.Services.AddSingleton<IJobQueueManager>(sp => sp.GetRequiredService<JobQueueManager>());
builder.Services.AddSingleton<IRouterEngine, RouterEngine>();
builder.Services.AddSingleton<IChannelManager, ChannelManager>();
builder.Services.AddSingleton<IStatusTracker, StatusTracker>();
builder.Services.AddSingleton<IConnectionManager, ConnectionManager>();
builder.Services.AddSingleton<ILockManager, LockManager>();

// Background Services
builder.Services.AddSingleton<JobDispatcherService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<JobDispatcherService>());

var app = builder.Build();

// Wire up the dispatcher to the job queue manager
var jobQueueManager = app.Services.GetRequiredService<JobQueueManager>();
var dispatcher = app.Services.GetRequiredService<JobDispatcherService>();
jobQueueManager.SetDispatcher(dispatcher);

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Serve static files from wwwroot
app.UseDefaultFiles();
app.UseStaticFiles();

// app.UseHttpsRedirection(); // Disabled for development with HTTP
app.UseCors("AllowAll");
app.UseAuthorization();

app.MapControllers();
app.MapHub<JobCentreHub>("/jobcentrehub");

// Health check endpoint
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }));

// SPA fallback for client-side routing
app.MapFallbackToFile("index.html");

app.Run();
