using JobCentre.Shared.Contracts;
using JobCentre.Shared.Models;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace JobCentre.Client;

/// <summary>
/// Extension methods for strongly-typed function registration
/// </summary>
public static class JobCentreWorkerExtensions
{
    /// <summary>
    /// Approach 1: Register function using shared model contract (MediatR-style)
    /// Provides compile-time type safety with automatic parameter extraction
    /// Requires shared library between Gateway and Worker
    /// </summary>
    /// <typeparam name="TRequest">Request type implementing IJobRequest</typeparam>
    /// <typeparam name="TResponse">Response type</typeparam>
    /// <param name="worker">The worker instance</param>
    /// <param name="handler">Handler function receiving strongly-typed request</param>
    /// <param name="description">Optional function description</param>
    public static void RegisterFunction<TRequest, TResponse>(
        this JobCentreWorker worker,
        Func<TRequest, Task<TResponse>> handler,
        string? description = null)
        where TRequest : IJobRequest<TResponse>, new()
    {
        var sampleRequest = new TRequest();
        var functionName = sampleRequest.FunctionName;
        var outputChannel = sampleRequest.ChannelName;

        // Extract required and optional parameters from the request type
        var properties = typeof(TRequest).GetProperties()
            .Where(p => p.Name != nameof(IJobRequest<TResponse>.FunctionName) &&
                       p.Name != nameof(IJobRequest<TResponse>.ChannelName))
            .ToList();

        var requiredParams = properties
            .Where(p => p.GetCustomAttributes(typeof(RequiredAttribute), true).Any())
            .Select(p => p.Name.ToLowerInvariant())
            .ToArray();

        var optionalParams = properties
            .Where(p => !p.GetCustomAttributes(typeof(RequiredAttribute), true).Any())
            .Select(p => p.Name.ToLowerInvariant())
            .ToArray();

        // Wrapper to convert dictionary to typed request
        async Task<object> TypedHandler(Dictionary<string, object> parameters)
        {
            // Convert dictionary to typed request using JSON serialization
            var json = JsonSerializer.Serialize(parameters);
            var typedRequest = JsonSerializer.Deserialize<TRequest>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? throw new InvalidOperationException($"Failed to deserialize request for {functionName}");

            // Validate the request
            var validationContext = new ValidationContext(typedRequest);
            var validationResults = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
            if (!Validator.TryValidateObject(typedRequest, validationContext, validationResults, true))
            {
                var errors = string.Join(", ", validationResults.Select(r => r.ErrorMessage));
                throw new ValidationException($"Request validation failed: {errors}");
            }

            var response = await handler(typedRequest);
            return response!;
        }

        worker.RegisterFunction(functionName, TypedHandler, outputChannel, requiredParams, optionalParams);
    }

    /// <summary>
    /// Approach 3: Register function using strongly-typed descriptors (convention-based)
    /// No shared library required, but both Worker and Gateway must use matching descriptors
    /// </summary>
    /// <param name="worker">The worker instance</param>
    /// <param name="functionDescriptor">Strongly-typed function descriptor</param>
    /// <param name="handler">Handler function</param>
    /// <param name="channelDescriptor">Strongly-typed channel descriptor</param>
    /// <param name="requiredParams">Required parameter names</param>
    /// <param name="optionalParams">Optional parameter names</param>
    public static void RegisterFunction(
        this JobCentreWorker worker,
        FunctionDescriptor functionDescriptor,
        Func<Dictionary<string, object>, Task<object>> handler,
        ChannelDescriptor channelDescriptor,
        string[]? requiredParams = null,
        string[]? optionalParams = null)
    {
        worker.RegisterFunction(
            functionDescriptor.Name,
            handler,
            channelDescriptor.Name,
            requiredParams,
            optionalParams);
    }

    /// <summary>
    /// Approach 3: Subscribe to channel using strongly-typed descriptor
    /// </summary>
    public static void SubscribeToChannel(
        this JobCentreWorker worker,
        ChannelDescriptor channelDescriptor,
        Action<object> handler)
    {
        worker.SubscribeToChannel(channelDescriptor.Name, handler);
    }

    /// <summary>
    /// Approach 3: Subscribe to channel with strongly-typed response deserialization
    /// </summary>
    public static void SubscribeToChannel<TResponse>(
        this JobCentreWorker worker,
        ChannelDescriptor channelDescriptor,
        Action<TResponse> handler)
    {
        worker.SubscribeToChannel(channelDescriptor.Name, message =>
        {
            try
            {
                var json = JsonSerializer.Serialize(message);
                var typedResponse = JsonSerializer.Deserialize<TResponse>(json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (typedResponse != null)
                {
                    handler(typedResponse);
                }
            }
            catch (Exception)
            {
                // Log or handle deserialization errors
                throw;
            }
        });
    }
}
