using JobCentre.Shared.Constants;

namespace JobCentre.Hub.Tests;

public class ConstantsTests
{
    [Fact]
    public void HubMethods_ShouldHaveExpectedValues()
    {
        // Assert
        Assert.Equal("RegisterService", HubMethods.RegisterService);
        Assert.Equal("OnJobAssigned", HubMethods.OnJobAssigned);
        Assert.Equal("AcknowledgeJob", HubMethods.AcknowledgeJob);
        Assert.Equal("CompleteJob", HubMethods.CompleteJob);
        Assert.Equal("FailJob", HubMethods.FailJob);
        Assert.Equal("SubscribeToChannel", HubMethods.SubscribeToChannel);
        Assert.Equal("OnChannelMessage", HubMethods.OnChannelMessage);
        Assert.Equal("JobRejected", HubMethods.JobRejected);
    }

    [Fact]
    public void HubMethods_RegisterService_ShouldBeConstant()
    {
        // Arrange
        var method = HubMethods.RegisterService;

        // Act & Assert
        Assert.NotEmpty(method);
        Assert.IsType<string>(method);
    }

    [Fact]
    public void HubMethods_OnJobAssigned_ShouldBeConstant()
    {
        // Arrange
        var method = HubMethods.OnJobAssigned;

        // Act & Assert
        Assert.NotEmpty(method);
        Assert.IsType<string>(method);
    }

    [Fact]
    public void HubMethods_AcknowledgeJob_ShouldBeConstant()
    {
        // Arrange
        var method = HubMethods.AcknowledgeJob;

        // Act & Assert
        Assert.NotEmpty(method);
        Assert.IsType<string>(method);
    }

    [Fact]
    public void HubMethods_CompleteJob_ShouldBeConstant()
    {
        // Arrange
        var method = HubMethods.CompleteJob;

        // Act & Assert
        Assert.NotEmpty(method);
        Assert.IsType<string>(method);
    }

    [Fact]
    public void HubMethods_FailJob_ShouldBeConstant()
    {
        // Arrange
        var method = HubMethods.FailJob;

        // Act & Assert
        Assert.NotEmpty(method);
        Assert.IsType<string>(method);
    }

    [Fact]
    public void HubMethods_SubscribeToChannel_ShouldBeConstant()
    {
        // Arrange
        var method = HubMethods.SubscribeToChannel;

        // Act & Assert
        Assert.NotEmpty(method);
        Assert.IsType<string>(method);
    }

    [Fact]
    public void HubMethods_OnChannelMessage_ShouldBeConstant()
    {
        // Arrange
        var method = HubMethods.OnChannelMessage;

        // Act & Assert
        Assert.NotEmpty(method);
        Assert.IsType<string>(method);
    }

    [Fact]
    public void HubMethods_JobRejected_ShouldBeConstant()
    {
        // Arrange
        var method = HubMethods.JobRejected;

        // Act & Assert
        Assert.NotEmpty(method);
        Assert.IsType<string>(method);
    }
}
