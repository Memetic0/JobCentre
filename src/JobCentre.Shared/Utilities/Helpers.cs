namespace JobCentre.Shared.Utilities;

/// <summary>
/// Helper methods for parsing time spans from strings
/// </summary>
public static class TimeSpanParser
{
    /// <summary>
    /// Parses a string like "24h", "30m", "60s" into a TimeSpan
    /// </summary>
    public static TimeSpan Parse(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Value cannot be null or empty", nameof(value));

        value = value.Trim().ToLowerInvariant();

        if (value.EndsWith("ms"))
        {
            var ms = int.Parse(value[..^2]);
            return TimeSpan.FromMilliseconds(ms);
        }

        if (value.EndsWith('s'))
        {
            var seconds = int.Parse(value[..^1]);
            return TimeSpan.FromSeconds(seconds);
        }

        if (value.EndsWith('m'))
        {
            var minutes = int.Parse(value[..^1]);
            return TimeSpan.FromMinutes(minutes);
        }

        if (value.EndsWith('h'))
        {
            var hours = int.Parse(value[..^1]);
            return TimeSpan.FromHours(hours);
        }

        if (value.EndsWith('d'))
        {
            var days = int.Parse(value[..^1]);
            return TimeSpan.FromDays(days);
        }

        // Try parsing as TimeSpan format
        return TimeSpan.Parse(value);
    }

    /// <summary>
    /// Tries to parse a string into a TimeSpan
    /// </summary>
    public static bool TryParse(string value, out TimeSpan result)
    {
        try
        {
            result = Parse(value);
            return true;
        }
        catch
        {
            result = TimeSpan.Zero;
            return false;
        }
    }
}

/// <summary>
/// Helper methods for parameter validation
/// </summary>
public static class ParameterValidator
{
    /// <summary>
    /// Validates that all required parameters are present
    /// </summary>
    public static void ValidateRequiredParameters(
        Dictionary<string, object> parameters,
        List<Models.Parameter> requiredParams)
    {
        var missingParams = requiredParams
            .Where(p => !parameters.ContainsKey(p.Name))
            .Select(p => p.Name)
            .ToList();

        if (missingParams.Count != 0)
        {
            throw new Exceptions.InvalidParametersException(
                $"Missing required parameters: {string.Join(", ", missingParams)}");
        }
    }

    /// <summary>
    /// Applies default values for optional parameters
    /// </summary>
    public static Dictionary<string, object> ApplyDefaultValues(
        Dictionary<string, object> parameters,
        List<Models.Parameter> optionalParams)
    {
        var result = new Dictionary<string, object>(parameters);

        foreach (var param in optionalParams)
        {
            if (!result.ContainsKey(param.Name) && param.DefaultValue != null)
            {
                result[param.Name] = param.DefaultValue;
            }
        }

        return result;
    }
}

/// <summary>
/// Helper methods for generating IDs
/// </summary>
public static class IdGenerator
{
    /// <summary>
    /// Generates a short, readable ID
    /// </summary>
    public static string GenerateShortId()
    {
        return Guid.NewGuid().ToString("N")[..12];
    }

    /// <summary>
    /// Generates a full GUID-based ID
    /// </summary>
    public static string GenerateId()
    {
        return Guid.NewGuid().ToString("N");
    }

    /// <summary>
    /// Generates a prefixed ID
    /// </summary>
    public static string GenerateId(string prefix)
    {
        return $"{prefix}-{GenerateShortId()}";
    }
}
