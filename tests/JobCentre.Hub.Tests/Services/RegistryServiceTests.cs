using JobCentre.Hub.Services;
using JobCentre.Hub.Services.Interfaces;
using JobCentre.Shared.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace JobCentre.Hub.Tests.Services;

public class RegistryServiceTests
{
    [Fact]
    public async Task RegisterServiceAsync_ShouldRegisterService()
    {
        // Arrange
        var service = new RegistryService(NullLogger<RegistryService>.Instance);
        var registration = new ServiceRegistration
        {
            ServiceId = "test-service",
            ServiceName = "TestService",
            Functions = new List<FunctionDefinition>
            {
                new FunctionDefinition
                {
                    Name = "TestFunction",
                    OutputChannel = "test-channel"
                }
            }
        };

        // Act
        var result = await service.RegisterServiceAsync(registration);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("test-service", result.ServiceId);
        Assert.Equal(ServiceStatus.Active, result.Status);
        Assert.NotEqual(default, result.RegisteredAt);
    }

    [Fact]
    public async Task GetActiveServicesAsync_ShouldReturnOnlyActiveServices()
    {
        // Arrange
        var service = new RegistryService(NullLogger<RegistryService>.Instance);
        await service.RegisterServiceAsync(new ServiceRegistration
        {
            ServiceId = "service1",
            ServiceName = "Service1",
            Functions = new()
        });

        // Act
        var active = await service.GetActiveServicesAsync();

        // Assert
        Assert.Single(active);
    }

    [Fact]
    public async Task DeregisterServiceAsync_ShouldRemoveService()
    {
        // Arrange
        var service = new RegistryService(NullLogger<RegistryService>.Instance);
        await service.RegisterServiceAsync(new ServiceRegistration
        {
            ServiceId = "test-service",
            ServiceName = "TestService",
            Functions = new()
        });

        // Act
        var result = await service.DeregisterServiceAsync("test-service");

        // Assert
        Assert.True(result);
        var active = await service.GetActiveServicesAsync();
        Assert.Empty(active);
    }

    [Fact]
    public async Task DeregisterServiceAsync_NonExistentService_ShouldReturnFalse()
    {
        // Arrange
        var service = new RegistryService(NullLogger<RegistryService>.Instance);

        // Act
        var result = await service.DeregisterServiceAsync("non-existent");

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task RegisterServiceAsync_DuplicateService_ShouldUpdate()
    {
        // Arrange
        var service = new RegistryService(NullLogger<RegistryService>.Instance);
        var registration1 = new ServiceRegistration
        {
            ServiceId = "test-service",
            ServiceName = "TestService",
            Functions = new List<FunctionDefinition>
            {
                new FunctionDefinition { Name = "Func1", OutputChannel = "channel1" }
            }
        };
        var registration2 = new ServiceRegistration
        {
            ServiceId = "test-service",
            ServiceName = "TestService",
            Functions = new List<FunctionDefinition>
            {
                new FunctionDefinition { Name = "Func2", OutputChannel = "channel2" }
            }
        };

        // Act
        await service.RegisterServiceAsync(registration1);
        await service.RegisterServiceAsync(registration2);

        // Assert
        var active = await service.GetActiveServicesAsync();
        Assert.Single(active);
        Assert.Single(active.First().Functions);
        Assert.Equal("Func2", active.First().Functions[0].Name);
    }

    [Fact]
    public async Task GetFunctionDefinitionAsync_ShouldReturnFunction()
    {
        // Arrange
        var service = new RegistryService(NullLogger<RegistryService>.Instance);
        await service.RegisterServiceAsync(new ServiceRegistration
        {
            ServiceId = "test-service",
            ServiceName = "TestService",
            Functions = new List<FunctionDefinition>
            {
                new FunctionDefinition { Name = "TestFunction", OutputChannel = "test-channel" }
            }
        });

        // Act
        var result = await service.GetFunctionDefinitionAsync("TestFunction");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("TestFunction", result.Name);
        Assert.Equal("test-channel", result.OutputChannel);
    }

    [Fact]
    public async Task GetFunctionDefinitionAsync_NonExistentFunction_ShouldReturnNull()
    {
        // Arrange
        var service = new RegistryService(NullLogger<RegistryService>.Instance);
        await service.RegisterServiceAsync(new ServiceRegistration
        {
            ServiceId = "test-service",
            ServiceName = "TestService",
            Functions = new()
        });

        // Act
        var result = await service.GetFunctionDefinitionAsync("NonExistentFunction");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetServiceByIdAsync_ShouldReturnService()
    {
        // Arrange
        var service = new RegistryService(NullLogger<RegistryService>.Instance);
        await service.RegisterServiceAsync(new ServiceRegistration
        {
            ServiceId = "test-service",
            ServiceName = "TestService",
            Functions = new()
        });

        // Act
        var result = await service.GetServiceByIdAsync("test-service");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("test-service", result.ServiceId);
    }

    [Fact]
    public async Task GetServiceByIdAsync_NonExistentService_ShouldReturnNull()
    {
        // Arrange
        var service = new RegistryService(NullLogger<RegistryService>.Instance);

        // Act
        var result = await service.GetServiceByIdAsync("non-existent");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateServiceHealthAsync_ShouldUpdateStatus()
    {
        // Arrange
        var service = new RegistryService(NullLogger<RegistryService>.Instance);
        var registration = await service.RegisterServiceAsync(new ServiceRegistration
        {
            ServiceId = "test-service",
            ServiceName = "TestService",
            Functions = new()
        });

        // Act
        await service.UpdateServiceHealthAsync("test-service", ServiceStatus.Unhealthy);

        // Assert
        var active = await service.GetActiveServicesAsync();
        Assert.Empty(active); // Unhealthy services are not active
    }

    [Fact]
    public async Task RegisterServiceAsync_ShouldSetRegisteredTimestamp()
    {
        // Arrange
        var service = new RegistryService(NullLogger<RegistryService>.Instance);
        var beforeRegister = DateTime.UtcNow;

        // Act
        var result = await service.RegisterServiceAsync(new ServiceRegistration
        {
            ServiceId = "test-service",
            ServiceName = "TestService",
            Functions = new()
        });

        // Assert
        Assert.True(result.RegisteredAt >= beforeRegister);
        Assert.True(result.RegisteredAt <= DateTime.UtcNow);
    }

    [Fact]
    public async Task GetActiveServicesAsync_MultipleServices_ShouldReturnAll()
    {
        // Arrange
        var service = new RegistryService(NullLogger<RegistryService>.Instance);
        await service.RegisterServiceAsync(new ServiceRegistration { ServiceId = "service1", ServiceName = "Service1", Functions = new() });
        await service.RegisterServiceAsync(new ServiceRegistration { ServiceId = "service2", ServiceName = "Service2", Functions = new() });
        await service.RegisterServiceAsync(new ServiceRegistration { ServiceId = "service3", ServiceName = "Service3", Functions = new() });

        // Act
        var active = await service.GetActiveServicesAsync();

        // Assert
        Assert.Equal(3, active.Count());
    }
}
