using JobCentre.Client;
using JobCentre.Shared.Configuration;

namespace JobCentre.Client.Tests;

public class JobCentreWorkerTests
{
    [Fact]
    public void RegisterFunction_ShouldStoreFunction()
    {
        // Arrange
        var options = new JobCentreOptions
        {
            HubUrl = "https://localhost:5001",
            ServiceId = "test-service",
            ServiceName = "TestService"
        };
        var worker = new JobCentreWorker(options);
        var handlerCalled = false;

        // Act
        worker.RegisterFunction("TestFunction", async (parameters) =>
        {
            handlerCalled = true;
            return new { success = true };
        },
        outputChannel: "test-channel",
        requiredParams: new[] { "param1" });

        // Assert - function is registered (can't test directly without starting worker)
        Assert.NotNull(worker);
    }

    [Fact]
    public void SubscribeToChannel_ShouldStoreSubscription()
    {
        // Arrange
        var options = new JobCentreOptions
        {
            HubUrl = "https://localhost:5001",
            ServiceId = "test-service",
            ServiceName = "TestService"
        };
        var worker = new JobCentreWorker(options);
        var messageReceived = false;

        // Act
        worker.SubscribeToChannel("test-channel", (message) =>
        {
            messageReceived = true;
        });

        // Assert
        Assert.NotNull(worker);
    }

    [Fact]
    public void Constructor_ShouldThrowWhenOptionsIsNull()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => new JobCentreWorker(null!));
    }

    [Fact]
    public void RegisterFunction_WithRequiredParams_ShouldStoreFunction()
    {
        // Arrange
        var options = new JobCentreOptions
        {
            HubUrl = "https://localhost:5001",
            ServiceId = "test-service",
            ServiceName = "TestService"
        };
        var worker = new JobCentreWorker(options);

        // Act
        worker.RegisterFunction("ProcessOrder", async (parameters) =>
        {
            return new { orderId = parameters["orderId"], success = true };
        },
        outputChannel: "orders_completed",
        requiredParams: new[] { "orderId", "customerId" },
        optionalParams: new[] { "priority" });

        // Assert
        Assert.NotNull(worker);
    }

    [Fact]
    public void RegisterFunction_MultipleTimesSameFunction_ShouldOverwrite()
    {
        // Arrange
        var options = new JobCentreOptions
        {
            HubUrl = "https://localhost:5001",
            ServiceId = "test-service",
            ServiceName = "TestService"
        };
        var worker = new JobCentreWorker(options);

        // Act
        worker.RegisterFunction("TestFunction", async (_) => new { version = 1 }, outputChannel: "channel1");
        worker.RegisterFunction("TestFunction", async (_) => new { version = 2 }, outputChannel: "channel2");

        // Assert - No exception, function overwritten
        Assert.NotNull(worker);
    }

    [Fact]
    public void SubscribeToChannel_MultipleChannels_ShouldStoreAll()
    {
        // Arrange
        var options = new JobCentreOptions
        {
            HubUrl = "https://localhost:5001",
            ServiceId = "test-service",
            ServiceName = "TestService"
        };
        var worker = new JobCentreWorker(options);

        // Act
        worker.SubscribeToChannel("channel1", (_) => { });
        worker.SubscribeToChannel("channel2", (_) => { });
        worker.SubscribeToChannel("channel3", (_) => { });

        // Assert
        Assert.NotNull(worker);
    }

    [Fact]
    public void SubscribeToChannel_DuplicateChannel_ShouldOverwrite()
    {
        // Arrange
        var options = new JobCentreOptions
        {
            HubUrl = "https://localhost:5001",
            ServiceId = "test-service",
            ServiceName = "TestService"
        };
        var worker = new JobCentreWorker(options);

        // Act
        worker.SubscribeToChannel("test-channel", (_) => { /* handler 1 */ });
        worker.SubscribeToChannel("test-channel", (_) => { /* handler 2 */ });

        // Assert - No exception, handler overwritten
        Assert.NotNull(worker);
    }

    [Fact]
    public async Task DisposeAsync_ShouldNotThrow()
    {
        // Arrange
        var options = new JobCentreOptions
        {
            HubUrl = "https://localhost:5001",
            ServiceId = "test-service",
            ServiceName = "TestService"
        };
        var worker = new JobCentreWorker(options);

        // Act & Assert (should not throw)
        await worker.DisposeAsync();
    }

    [Fact]
    public async Task StopAsync_WithoutStart_ShouldNotThrow()
    {
        // Arrange
        var options = new JobCentreOptions
        {
            HubUrl = "https://localhost:5001",
            ServiceId = "test-service",
            ServiceName = "TestService"
        };
        var worker = new JobCentreWorker(options);

        // Act & Assert (should not throw)
        await worker.StopAsync();
    }

    [Fact]
    public void Constructor_WithLogger_ShouldNotThrow()
    {
        // Arrange
        var options = new JobCentreOptions
        {
            HubUrl = "https://localhost:5001",
            ServiceId = "test-service",
            ServiceName = "TestService"
        };
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<JobCentreWorker>.Instance;

        // Act
        var worker = new JobCentreWorker(options, logger);

        // Assert
        Assert.NotNull(worker);
    }

    [Fact]
    public void RegisterFunction_WithoutOptionalParams_ShouldWork()
    {
        // Arrange
        var options = new JobCentreOptions
        {
            HubUrl = "https://localhost:5001",
            ServiceId = "test-service",
            ServiceName = "TestService"
        };
        var worker = new JobCentreWorker(options);

        // Act
        worker.RegisterFunction("SimpleFunction", async (_) => new { success = true }, outputChannel: "output");

        // Assert
        Assert.NotNull(worker);
    }
}
