using Microsoft.Extensions.DependencyInjection;
using JobCentre.Shared.Configuration;

namespace JobCentre.Client.Extensions;

/// <summary>
/// Extension methods for registering JobCentre client services
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds JobCentre client services to the DI container
    /// </summary>
    public static IServiceCollection AddJobCentreClient(
        this IServiceCollection services,
        Action<JobCentreOptions> configure)
    {
        var options = new JobCentreOptions();
        configure(options);

        services.AddSingleton(options);
        services.AddSingleton<JobCentreWorker>();

        return services;
    }
}
