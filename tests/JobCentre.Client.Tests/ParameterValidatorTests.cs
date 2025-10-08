using JobCentre.Shared.Interfaces;
using JobCentre.Shared.Models;

namespace JobCentre.Client.Tests;

public class ParameterValidatorTests
{
    [Fact]
    public void Validate_AllRequiredParamsPresent_ShouldSucceed()
    {
        // Arrange
        var validator = new ParameterValidator();
        var parameters = new Dictionary<string, object>
        {
            ["param1"] = "value1",
            ["param2"] = 42
        };
        var function = new FunctionDefinition
        {
            Name = "TestFunction",
            RequiredParams = new List<Parameter>
            {
                new Parameter { Name = "param1", Type = "string" },
                new Parameter { Name = "param2", Type = "int" }
            },
            OptionalParams = new List<Parameter>()
        };

        // Act
        var result = validator.Validate(parameters, function);

        // Assert
        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_MissingRequiredParam_ShouldFail()
    {
        // Arrange
        var validator = new ParameterValidator();
        var parameters = new Dictionary<string, object>
        {
            ["param1"] = "value1"
        };
        var function = new FunctionDefinition
        {
            Name = "TestFunction",
            RequiredParams = new List<Parameter>
            {
                new Parameter { Name = "param1", Type = "string" },
                new Parameter { Name = "param2", Type = "int" }
            },
            OptionalParams = new List<Parameter>()
        };

        // Act
        var result = validator.Validate(parameters, function);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("param2"));
    }

    [Fact]
    public void Validate_OptionalParamWithDefault_ShouldApplyDefault()
    {
        // Arrange
        var validator = new ParameterValidator();
        var parameters = new Dictionary<string, object>
        {
            ["param1"] = "value1"
        };
        var function = new FunctionDefinition
        {
            Name = "TestFunction",
            RequiredParams = new List<Parameter>
            {
                new Parameter { Name = "param1", Type = "string" }
            },
            OptionalParams = new List<Parameter>
            {
                new Parameter { Name = "param2", Type = "string", DefaultValue = "default" }
            }
        };

        // Act
        var result = validator.Validate(parameters, function);

        // Assert
        Assert.True(result.IsValid);
        Assert.True(result.ValidatedParameters.ContainsKey("param2"));
        Assert.Equal("default", result.ValidatedParameters["param2"]);
    }

    [Fact]
    public void Validate_OptionalParamProvided_ShouldNotApplyDefault()
    {
        // Arrange
        var validator = new ParameterValidator();
        var parameters = new Dictionary<string, object>
        {
            ["param1"] = "value1",
            ["param2"] = "provided"
        };
        var function = new FunctionDefinition
        {
            Name = "TestFunction",
            RequiredParams = new List<Parameter>
            {
                new Parameter { Name = "param1", Type = "string" }
            },
            OptionalParams = new List<Parameter>
            {
                new Parameter { Name = "param2", Type = "string", DefaultValue = "default" }
            }
        };

        // Act
        var result = validator.Validate(parameters, function);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal("provided", result.ValidatedParameters["param2"]);
    }

    [Fact]
    public void Validate_NoRequiredParams_ShouldSucceed()
    {
        // Arrange
        var validator = new ParameterValidator();
        var parameters = new Dictionary<string, object>();
        var function = new FunctionDefinition
        {
            Name = "TestFunction",
            RequiredParams = new List<Parameter>(),
            OptionalParams = new List<Parameter>()
        };

        // Act
        var result = validator.Validate(parameters, function);

        // Assert
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_MultipleRequiredParamsMissing_ShouldFailWithMultipleErrors()
    {
        // Arrange
        var validator = new ParameterValidator();
        var parameters = new Dictionary<string, object>();
        var function = new FunctionDefinition
        {
            Name = "TestFunction",
            RequiredParams = new List<Parameter>
            {
                new Parameter { Name = "param1", Type = "string" },
                new Parameter { Name = "param2", Type = "int" },
                new Parameter { Name = "param3", Type = "bool" }
            },
            OptionalParams = new List<Parameter>()
        };

        // Act
        var result = validator.Validate(parameters, function);

        // Assert
        Assert.False(result.IsValid);
        Assert.Equal(3, result.Errors.Count);
    }

    [Fact]
    public void ValidationResult_Success_ShouldCreateValidResult()
    {
        // Arrange
        var parameters = new Dictionary<string, object>
        {
            ["key"] = "value"
        };

        // Act
        var result = ValidationResult.Success(parameters);

        // Assert
        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        Assert.Equal(parameters, result.ValidatedParameters);
    }

    [Fact]
    public void ValidationResult_Failure_ShouldCreateInvalidResult()
    {
        // Arrange
        ReadOnlySpan<string> errors = new[] { "error1", "error2" };

        // Act
        var result = ValidationResult.Failure(errors);

        // Assert
        Assert.False(result.IsValid);
        Assert.Equal(2, result.Errors.Count);
        Assert.Contains("error1", result.Errors);
        Assert.Contains("error2", result.Errors);
    }

    [Fact]
    public void Validate_OptionalParamWithoutDefault_ShouldNotAddParam()
    {
        // Arrange
        var validator = new ParameterValidator();
        var parameters = new Dictionary<string, object>
        {
            ["param1"] = "value1"
        };
        var function = new FunctionDefinition
        {
            Name = "TestFunction",
            RequiredParams = new List<Parameter>
            {
                new Parameter { Name = "param1", Type = "string" }
            },
            OptionalParams = new List<Parameter>
            {
                new Parameter { Name = "param2", Type = "string", DefaultValue = null }
            }
        };

        // Act
        var result = validator.Validate(parameters, function);

        // Assert
        Assert.True(result.IsValid);
        Assert.False(result.ValidatedParameters.ContainsKey("param2"));
    }
}
