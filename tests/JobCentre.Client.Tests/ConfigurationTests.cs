using JobCentre.Shared.Configuration;

namespace JobCentre.Client.Tests;

public class ConfigurationTests
{
    [Fact]
    public void JobCentreOptions_DefaultValues_ShouldBeSet()
    {
        // Arrange & Act
        var options = new JobCentreOptions
        {
            HubUrl = "https://localhost:5001",
            ServiceId = "test-service",
            ServiceName = "TestService"
        };

        // Assert
        Assert.Equal("https://localhost:5001", options.HubUrl);
        Assert.Equal("test-service", options.ServiceId);
        Assert.Equal("TestService", options.ServiceName);
    }

    [Fact]
    public void JobCentreOptions_AllProperties_ShouldGetAndSet()
    {
        // Arrange & Act
        var options = new JobCentreOptions
        {
            HubUrl = "https://hub.example.com",
            ServiceId = "order-service-001",
            ServiceName = "OrderService",
            HealthEndpoint = "http://localhost:5000/health",
            AutoReconnect = true,
            MaxRetries = 10,
            RetryDelay = TimeSpan.FromSeconds(5)
        };

        // Assert
        Assert.Equal("https://hub.example.com", options.HubUrl);
        Assert.Equal("order-service-001", options.ServiceId);
        Assert.Equal("OrderService", options.ServiceName);
        Assert.Equal("http://localhost:5000/health", options.HealthEndpoint);
        Assert.True(options.AutoReconnect);
        Assert.Equal(10, options.MaxRetries);
        Assert.Equal(TimeSpan.FromSeconds(5), options.RetryDelay);
    }

    [Fact]
    public void JobCentreOptions_HubUrl_CanBeSet()
    {
        // Arrange
        var options = new JobCentreOptions();

        // Act
        options.HubUrl = "https://test.com";

        // Assert
        Assert.Equal("https://test.com", options.HubUrl);
    }

    [Fact]
    public void JobCentreOptions_ServiceIdentifiers_CanBeSet()
    {
        // Arrange
        var options = new JobCentreOptions();

        // Act
        options.ServiceId = "my-service";
        options.ServiceName = "MyService";

        // Assert
        Assert.Equal("my-service", options.ServiceId);
        Assert.Equal("MyService", options.ServiceName);
    }
}
