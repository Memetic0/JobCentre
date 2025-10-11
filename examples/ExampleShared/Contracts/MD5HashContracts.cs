using System.ComponentModel.DataAnnotations;
using JobCentre.Shared.Contracts;

namespace ExampleShared.Contracts;

/// <summary>
/// Example of Approach 1: Shared Model Contract
/// This provides compile-time type safety when both Gateway and Worker
/// can reference this shared library
/// </summary>
public class MD5HashMatcherRequest : IJobRequest<MD5HashMatcherResponse>
{
    public string FunctionName => "MD5HashMatcher";

    public string ChannelName => "hash_check_results";

    [Required]
    public string Strings { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^[a-f0-9]{32}$", ErrorMessage = "Hash must be a valid 32-character MD5 hash")]
    public string Hash { get; set; } = string.Empty;

    public Dictionary<string, object> ToParameters()
    {
        return new Dictionary<string, object>
        {
            ["strings"] = Strings,
            ["hash"] = Hash
        };
    }
}

/// <summary>
/// Response model for MD5 hash matcher
/// </summary>
public class MD5HashMatcherResponse
{
    public bool Success { get; set; }
    public bool HashFound { get; set; }
    public string? TargetHash { get; set; }
    public string? MatchedString { get; set; }
    public int? MatchedIndex { get; set; }
    public int TotalStringsChecked { get; set; }
    public DateTime CheckedAt { get; set; }
}
