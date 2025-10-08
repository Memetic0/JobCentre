using JobCentre.Shared.Models;

namespace JobCentre.Shared.Interfaces;

/// <summary>
/// Service for validating function parameters
/// </summary>
public interface IParameterValidator
{
    /// <summary>
    /// Validates parameters against function definition
    /// </summary>
    ValidationResult Validate(Dictionary<string, object> parameters, FunctionDefinition function);
}

/// <summary>
/// Result of parameter validation
/// </summary>
public class ValidationResult
{
    public bool IsValid { get; set; }
    
    public List<string> Errors { get; set; } = new();
    
    public Dictionary<string, object> ValidatedParameters { get; set; } = new();

    public static ValidationResult Success(Dictionary<string, object> parameters)
    {
        return new ValidationResult
        {
            IsValid = true,
            ValidatedParameters = parameters
        };
    }

    public static ValidationResult Failure(params ReadOnlySpan<string> errors)
    {
        return new ValidationResult
        {
            IsValid = false,
            Errors = errors.ToArray().ToList()
        };
    }
}

/// <summary>
/// Default implementation of parameter validator
/// </summary>
public class ParameterValidator : IParameterValidator
{
    public ValidationResult Validate(Dictionary<string, object> parameters, FunctionDefinition function)
    {
        var errors = new List<string>();

        // Check required parameters
        foreach (var required in function.RequiredParams)
        {
            if (!parameters.ContainsKey(required.Name))
            {
                errors.Add($"Missing required parameter: {required.Name}");
            }
        }

        if (errors.Count > 0)
        {
            return ValidationResult.Failure(errors.ToArray());
        }

        // Apply defaults for optional parameters
        var validated = new Dictionary<string, object>(parameters);
        foreach (var optional in function.OptionalParams)
        {
            if (!validated.ContainsKey(optional.Name) && optional.DefaultValue != null)
            {
                validated[optional.Name] = optional.DefaultValue;
            }
        }

        return ValidationResult.Success(validated);
    }
}
