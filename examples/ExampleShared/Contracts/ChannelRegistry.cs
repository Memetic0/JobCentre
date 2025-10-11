using JobCentre.Shared.Contracts;

namespace ExampleShared.Contracts;

/// <summary>
/// Example registry for Approach 3: Convention-based channel descriptors
///
/// IMPORTANT: This file demonstrates how to create matching channel/function
/// descriptors in SEPARATE codebases (no shared library) without magic strings.
///
/// Both Worker and Gateway should copy this pattern and ensure they use
/// the SAME domain and identifier strings for each channel/function pair.
///
/// Validation happens at startup to catch mismatches early.
/// </summary>
public static class ChannelRegistry
{
    // Approach 3a: Domain.Function convention
    public static class Hashing
    {
        private const string Domain = "hashing";

        public static class MD5Matcher
        {
            public static readonly FunctionDescriptor Function =
                FunctionDescriptor.Create("Hashing", "MD5Matcher");

            public static readonly ChannelDescriptor ResultChannel =
                ChannelDescriptor.FromDomainAndFunction(Domain, "md5_matcher");
        }
    }

    // Text processing functions
    public static class Text
    {
        private const string Domain = "text";

        public static class WordCounter
        {
            public static readonly FunctionDescriptor Function =
                FunctionDescriptor.Create("Text", "WordCounter");

            public static readonly ChannelDescriptor ResultChannel =
                ChannelDescriptor.FromDomainAndFunction(Domain, "word_counter");
        }
    }

    // Approach 3b: Prefix:Identifier convention
    public static class Orders
    {
        public static class Processing
        {
            public static readonly FunctionDescriptor Function =
                FunctionDescriptor.FromName("ProcessOrder");

            public static readonly ChannelDescriptor ResultChannel =
                ChannelDescriptor.Create("results", "order_processing");
        }
    }

    // Approach 3c: Custom naming
    public static class Analytics
    {
        public static class ReportGeneration
        {
            public static readonly FunctionDescriptor Function =
                FunctionDescriptor.FromName("GenerateReport");

            public static readonly ChannelDescriptor ResultChannel =
                ChannelDescriptor.FromName("analytics.reports");
        }
    }
}

/// <summary>
/// Example usage patterns for all three approaches
/// </summary>
public static class UsageExamples
{
    /// <summary>
    /// Approach 1: Shared Model Contracts (requires shared library)
    /// - Compile-time type safety
    /// - Automatic serialization
    /// - Parameter validation
    /// </summary>
    public static void Approach1_SharedModelExample()
    {
        // In Gateway:
        var request = new MD5HashMatcherRequest
        {
            Strings = "hello:world:test",
            Hash = "5d41402abc4b2a76b9719d911017c592"
        };

        // Submit with type safety - parameters automatically converted
        // var jobId = await gateway.SubmitJobAsync(request);

        // In Worker:
        // worker.RegisterFunction<MD5HashMatcherRequest, MD5HashMatcherResponse>(handler);
    }

    /// <summary>
    /// Approach 2: Magic Strings (existing approach - no shared library needed)
    /// - Simple and flexible
    /// - No compile-time safety
    /// - Risk of typos
    /// </summary>
    public static void Approach2_MagicStringsExample()
    {
        // In Gateway:
        string functionName = "MD5HashMatcher";
        string channelName = "hash_check_results";

        // In Worker:
        // worker.RegisterFunction("MD5HashMatcher", handler, "hash_check_results", ...);
        // worker.SubscribeToChannel("hash_check_results", ...);
    }

    /// <summary>
    /// Approach 3: Strongly-typed Descriptors (no shared library, no magic strings)
    /// - Convention-based naming
    /// - Compile-time safety within each project
    /// - Validation at startup to catch mismatches
    /// - No reflection or codegen
    /// </summary>
    public static void Approach3_ConventionBasedExample()
    {
        // Both projects copy the same pattern:

        // Project 1 (Worker):
        var workerFunction = FunctionDescriptor.Create("Hashing", "MD5Matcher");
        var workerChannel = ChannelDescriptor.FromDomainAndFunction("hashing", "md5_matcher");
        // worker.RegisterFunction(workerFunction, handler, workerChannel, ...);

        // Project 2 (Gateway):
        var gatewayFunction = FunctionDescriptor.Create("Hashing", "MD5Matcher");
        var gatewayChannel = ChannelDescriptor.FromDomainAndFunction("hashing", "md5_matcher");
        // gateway.SubscribeToChannel(gatewayChannel, ...);

        // If the strings don't match exactly, validation will fail at startup
        // Refactoring is easier: change in one place, copy to other project
    }
}
