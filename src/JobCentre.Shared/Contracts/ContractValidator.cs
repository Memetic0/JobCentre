namespace JobCentre.Shared.Contracts;

/// <summary>
/// Validates that channel and function descriptors match conventions
/// Use at startup to catch mismatches between Worker and Gateway early
/// </summary>
public class ContractValidator
{
    private readonly Action<string>? _logInfo;
    private readonly Action<string>? _logWarning;
    private readonly Action<string>? _logError;
    private readonly List<(FunctionDescriptor Function, ChannelDescriptor Channel)> _registrations = new();

    public ContractValidator(
        Action<string>? logInfo = null,
        Action<string>? logWarning = null,
        Action<string>? logError = null)
    {
        _logInfo = logInfo;
        _logWarning = logWarning;
        _logError = logError;
    }

    /// <summary>
    /// Register a function/channel pair for validation
    /// </summary>
    public void RegisterPair(FunctionDescriptor function, ChannelDescriptor channel)
    {
        _registrations.Add((function, channel));
    }

    /// <summary>
    /// Validate all registered pairs follow conventions
    /// </summary>
    public ValidationSummary Validate()
    {
        var summary = new ValidationSummary();

        foreach (var (function, channel) in _registrations)
        {
            ValidatePair(function, channel, summary);
        }

        LogSummary(summary);

        return summary;
    }

    private void ValidatePair(
        FunctionDescriptor function,
        ChannelDescriptor channel,
        ValidationSummary summary)
    {
        summary.TotalPairs++;

        // Check if names are reasonable lengths
        if (function.Name.Length < 3)
        {
            summary.AddWarning($"Function '{function.Name}' name is very short (< 3 chars)");
        }

        if (channel.Name.Length < 3)
        {
            summary.AddWarning($"Channel '{channel.Name}' name is very short (< 3 chars)");
        }

        // Check for common conventions
        if (channel.Name.Contains(".."))
        {
            summary.AddError($"Channel '{channel.Name}' contains double dots");
        }

        if (function.Name.Contains(" "))
        {
            summary.AddError($"Function '{function.Name}' contains spaces");
        }

        // Check for suspicious patterns
        if (channel.Name.Equals("test", StringComparison.OrdinalIgnoreCase) ||
            function.Name.Equals("test", StringComparison.OrdinalIgnoreCase))
        {
            summary.AddWarning($"Found test names: function='{function.Name}', channel='{channel.Name}'");
        }

        // Validate convention consistency
        if (channel.Name.Contains(".") && channel.Name.Contains(":"))
        {
            summary.AddWarning($"Channel '{channel.Name}' mixes dot and colon separators");
        }

        summary.ValidPairs++;
    }

    private void LogSummary(ValidationSummary summary)
    {
        _logInfo?.Invoke($"Contract validation complete: {summary.ValidPairs}/{summary.TotalPairs} pairs validated");

        foreach (var error in summary.Errors)
        {
            _logError?.Invoke($"Contract validation error: {error}");
        }

        foreach (var warning in summary.Warnings)
        {
            _logWarning?.Invoke($"Contract validation warning: {warning}");
        }
    }
}

/// <summary>
/// Summary of validation results
/// </summary>
public class ValidationSummary
{
    public int TotalPairs { get; set; }
    public int ValidPairs { get; set; }
    public List<string> Errors { get; } = new();
    public List<string> Warnings { get; } = new();

    public bool HasErrors => Errors.Any();
    public bool HasWarnings => Warnings.Any();
    public bool IsValid => !HasErrors;

    public void AddError(string error) => Errors.Add(error);
    public void AddWarning(string warning) => Warnings.Add(warning);
}

/// <summary>
/// Extension methods for contract validation
/// </summary>
public static class ContractValidatorExtensions
{
    /// <summary>
    /// Throws if validation fails with errors
    /// </summary>
    public static void ThrowIfInvalid(this ValidationSummary summary)
    {
        if (summary.HasErrors)
        {
            var errorMessage = string.Join(Environment.NewLine, summary.Errors);
            throw new InvalidOperationException(
                $"Contract validation failed with {summary.Errors.Count} error(s):{Environment.NewLine}{errorMessage}");
        }
    }

    /// <summary>
    /// Validates that two descriptors match (for testing cross-project consistency)
    /// </summary>
    public static bool Matches(this FunctionDescriptor descriptor, FunctionDescriptor other)
    {
        return descriptor.Equals(other);
    }

    /// <summary>
    /// Validates that two channel descriptors match (for testing cross-project consistency)
    /// </summary>
    public static bool Matches(this ChannelDescriptor descriptor, ChannelDescriptor other)
    {
        return descriptor.Equals(other);
    }
}

/// <summary>
/// Example usage demonstrating validation at startup
/// </summary>
public static class ValidationExamples
{
    public static void ValidateWorkerContracts(Action<string>? logInfo = null, Action<string>? logError = null)
    {
        var validator = new ContractValidator(
            logInfo: logInfo,
            logWarning: (msg) => logInfo?.Invoke($"WARNING: {msg}"),
            logError: logError);

        // Register all function/channel pairs
        validator.RegisterPair(
            FunctionDescriptor.Create("Hashing", "MD5Matcher"),
            ChannelDescriptor.FromDomainAndFunction("hashing", "md5_matcher"));

        validator.RegisterPair(
            FunctionDescriptor.FromName("ProcessOrder"),
            ChannelDescriptor.Create("results", "order_processing"));

        // Validate at startup
        var summary = validator.Validate();

        // Optionally throw if invalid
        if (summary.HasErrors)
        {
            logError?.Invoke("Contract validation failed! Fix errors before starting.");
            summary.ThrowIfInvalid();
        }
    }

    /// <summary>
    /// Cross-project validation: Test that Worker and Gateway use matching descriptors
    /// This should be in a shared test project or integration test
    /// </summary>
    public static void ValidateCrossProjectConsistency()
    {
        // Define Worker descriptors
        var workerFunction = FunctionDescriptor.Create("Hashing", "MD5Matcher");
        var workerChannel = ChannelDescriptor.FromDomainAndFunction("hashing", "md5_matcher");

        // Define Gateway descriptors (should be copied exactly)
        var gatewayFunction = FunctionDescriptor.Create("Hashing", "MD5Matcher");
        var gatewayChannel = ChannelDescriptor.FromDomainAndFunction("hashing", "md5_matcher");

        // Validate they match
        if (!workerFunction.Matches(gatewayFunction))
        {
            throw new InvalidOperationException(
                $"Function descriptors don't match! Worker: '{workerFunction}', Gateway: '{gatewayFunction}'");
        }

        if (!workerChannel.Matches(gatewayChannel))
        {
            throw new InvalidOperationException(
                $"Channel descriptors don't match! Worker: '{workerChannel}', Gateway: '{gatewayChannel}'");
        }
    }
}
