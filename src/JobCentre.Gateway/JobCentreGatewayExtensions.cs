using JobCentre.Shared.Contracts;
using JobCentre.Shared.Models;
using System.ComponentModel.DataAnnotations;

namespace JobCentre.Gateway;

/// <summary>
/// Extension methods for strongly-typed job submission
/// </summary>
public static class JobCentreGatewayExtensions
{
    /// <summary>
    /// Approach 1: Submit job using shared model contract (MediatR-style)
    /// Provides compile-time type safety with automatic parameter extraction and validation
    /// Requires shared library between Gateway and Worker
    /// </summary>
    /// <typeparam name="TRequest">Request type implementing IJobRequest</typeparam>
    /// <typeparam name="TResponse">Response type</typeparam>
    /// <param name="gateway">The gateway instance</param>
    /// <param name="request">Strongly-typed request</param>
    /// <param name="priority">Job priority</param>
    /// <returns>Job submission response</returns>
    public static async Task<JobSubmissionResponse> SubmitJobAsync<TRequest, TResponse>(
        this JobCentreGateway gateway,
        TRequest request,
        JobPriority priority = JobPriority.Normal)
        where TRequest : IJobRequest<TResponse>
    {
        // Validate the request
        var validationContext = new ValidationContext(request);
        var validationResults = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        if (!Validator.TryValidateObject(request, validationContext, validationResults, true))
        {
            var errors = string.Join(", ", validationResults.Select(r => r.ErrorMessage));
            throw new ValidationException($"Request validation failed: {errors}");
        }

        // Convert to JobSubmissionRequest
        var jobRequest = new JobSubmissionRequest
        {
            FunctionName = request.FunctionName,
            Parameters = request.ToParameters(),
            Priority = priority
        };

        return await gateway.SubmitJobAsync(jobRequest);
    }

    /// <summary>
    /// Approach 3: Submit job using strongly-typed descriptors (convention-based)
    /// No shared library required, but both Worker and Gateway must use matching descriptors
    /// </summary>
    /// <param name="gateway">The gateway instance</param>
    /// <param name="functionDescriptor">Strongly-typed function descriptor</param>
    /// <param name="parameters">Job parameters</param>
    /// <param name="priority">Job priority</param>
    /// <returns>Job submission response</returns>
    public static async Task<JobSubmissionResponse> SubmitJobAsync(
        this JobCentreGateway gateway,
        FunctionDescriptor functionDescriptor,
        Dictionary<string, object> parameters,
        JobPriority priority = JobPriority.Normal)
    {
        var jobRequest = new JobSubmissionRequest
        {
            FunctionName = functionDescriptor.Name,
            Parameters = parameters,
            Priority = priority
        };

        return await gateway.SubmitJobAsync(jobRequest);
    }
}
