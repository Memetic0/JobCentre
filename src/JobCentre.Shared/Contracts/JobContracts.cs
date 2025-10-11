using System.ComponentModel.DataAnnotations;

namespace JobCentre.Shared.Contracts;

/// <summary>
/// Approach 1: Shared Model Contracts (MediatR-style)
/// Use this when you have a shared library between Gateway and Worker
/// Provides compile-time type safety and automatic channel name derivation
/// </summary>
/// <typeparam name="TResponse">The response type for this job request</typeparam>
public interface IJobRequest<TResponse>
{
    /// <summary>
    /// The function name this request maps to
    /// </summary>
    string FunctionName { get; }

    /// <summary>
    /// The channel name where results will be published
    /// </summary>
    string ChannelName { get; }

    /// <summary>
    /// Converts the request to a parameters dictionary for job submission
    /// </summary>
    Dictionary<string, object> ToParameters();
}

/// <summary>
/// Approach 3: Strongly-typed Channel Descriptor
/// Use this when you DON'T have a shared library but want to avoid magic strings
/// Uses convention-based validation without reflection or codegen
/// </summary>
public sealed class ChannelDescriptor : IEquatable<ChannelDescriptor>
{
    private ChannelDescriptor(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Channel name cannot be null or whitespace", nameof(name));

        Name = name;
    }

    /// <summary>
    /// The channel name
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Creates a channel descriptor from a prefix and identifier
    /// Convention: {prefix}:{identifier}
    /// Both Worker and Gateway must use the same prefix and identifier
    /// </summary>
    public static ChannelDescriptor Create(string prefix, string identifier)
    {
        if (string.IsNullOrWhiteSpace(prefix))
            throw new ArgumentException("Prefix cannot be null or whitespace", nameof(prefix));
        if (string.IsNullOrWhiteSpace(identifier))
            throw new ArgumentException("Identifier cannot be null or whitespace", nameof(identifier));

        return new ChannelDescriptor($"{prefix}:{identifier}");
    }

    /// <summary>
    /// Creates a channel descriptor from a domain and function name
    /// Convention: {domain}.{functionName}.results
    /// Example: "hashing.md5_matcher.results"
    /// </summary>
    public static ChannelDescriptor FromDomainAndFunction(string domain, string functionName)
    {
        if (string.IsNullOrWhiteSpace(domain))
            throw new ArgumentException("Domain cannot be null or whitespace", nameof(domain));
        if (string.IsNullOrWhiteSpace(functionName))
            throw new ArgumentException("Function name cannot be null or whitespace", nameof(functionName));

        var normalizedDomain = NormalizeName(domain);
        var normalizedFunction = NormalizeName(functionName);

        return new ChannelDescriptor($"{normalizedDomain}.{normalizedFunction}.results");
    }

    /// <summary>
    /// Creates a channel descriptor with a custom naming convention
    /// </summary>
    public static ChannelDescriptor FromName(string name)
    {
        return new ChannelDescriptor(name);
    }

    /// <summary>
    /// Implicit conversion to string
    /// </summary>
    public static implicit operator string(ChannelDescriptor descriptor) => descriptor.Name;

    /// <summary>
    /// Normalizes a name to lowercase with underscores
    /// </summary>
    private static string NormalizeName(string name)
    {
        return name.ToLowerInvariant().Replace(' ', '_').Replace('-', '_');
    }

    public bool Equals(ChannelDescriptor? other)
    {
        if (other is null) return false;
        return Name.Equals(other.Name, StringComparison.OrdinalIgnoreCase);
    }

    public override bool Equals(object? obj) => Equals(obj as ChannelDescriptor);

    public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Name);

    public override string ToString() => Name;
}

/// <summary>
/// Strongly-typed function descriptor
/// Use with ChannelDescriptor for compile-time safety without shared models
/// </summary>
public sealed class FunctionDescriptor : IEquatable<FunctionDescriptor>
{
    private FunctionDescriptor(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Function name cannot be null or whitespace", nameof(name));

        Name = name;
    }

    /// <summary>
    /// The function name
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Creates a function descriptor from domain and function name
    /// Convention: {Domain}{FunctionName} in PascalCase
    /// Example: "HashingMD5Matcher"
    /// </summary>
    public static FunctionDescriptor Create(string domain, string functionName)
    {
        if (string.IsNullOrWhiteSpace(domain))
            throw new ArgumentException("Domain cannot be null or whitespace", nameof(domain));
        if (string.IsNullOrWhiteSpace(functionName))
            throw new ArgumentException("Function name cannot be null or whitespace", nameof(functionName));

        return new FunctionDescriptor($"{domain}{functionName}");
    }

    /// <summary>
    /// Creates a function descriptor from a name
    /// </summary>
    public static FunctionDescriptor FromName(string name)
    {
        return new FunctionDescriptor(name);
    }

    /// <summary>
    /// Implicit conversion to string
    /// </summary>
    public static implicit operator string(FunctionDescriptor descriptor) => descriptor.Name;

    public bool Equals(FunctionDescriptor? other)
    {
        if (other is null) return false;
        return Name.Equals(other.Name, StringComparison.Ordinal);
    }

    public override bool Equals(object? obj) => Equals(obj as FunctionDescriptor);

    public override int GetHashCode() => Name.GetHashCode(StringComparison.Ordinal);

    public override string ToString() => Name;
}

/// <summary>
/// Validation result for channel/function naming conventions
/// </summary>
public class ContractValidationResult
{
    public bool IsValid { get; init; }
    public string? ErrorMessage { get; init; }
    public List<string> Warnings { get; init; } = new();

    public static ContractValidationResult Success() => new() { IsValid = true };

    public static ContractValidationResult Failure(string errorMessage) => new()
    {
        IsValid = false,
        ErrorMessage = errorMessage
    };

    public static ContractValidationResult Warning(string warningMessage) => new()
    {
        IsValid = true,
        Warnings = new List<string> { warningMessage }
    };
}
