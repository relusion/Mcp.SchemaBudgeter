using System.Text;
using System.Text.Json.Nodes;
using Mcp.SchemaBudgeter.Stages;

namespace Mcp.SchemaBudgeter.Tests.Stages;

public class ParseStageTests
{
    [Fact]
    public void Parse_ValidJson_ReturnsSuccess()
    {
        // Arrange
        var json = """{"type": "object", "properties": {"name": {"type": "string"}}}"""u8.ToArray();

        // Act
        var result = ParseStage.Parse(json);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Node);
        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public void Parse_ValidJsonWithNullLiteral_ReturnsSuccess()
    {
        // Arrange
        var json = "null"u8.ToArray();

        // Act
        var result = ParseStage.Parse(json);

        // Assert
        // JSON "null" literal is valid JSON but unusual for a schema
        // The Node may be null because JsonNode.Parse("null") returns null in .NET
        Assert.True(result.IsSuccess);
        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public void Parse_EmptyObject_ReturnsSuccess()
    {
        // Arrange
        var json = "{}"u8.ToArray();

        // Act
        var result = ParseStage.Parse(json);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.IsType<JsonObject>(result.Node);
    }

    [Fact]
    public void Parse_InvalidJson_ReturnsFailed()
    {
        // Arrange
        var json = "{invalid json"u8.ToArray();

        // Act
        var result = ParseStage.Parse(json);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Null(result.Node);
        Assert.NotNull(result.ErrorMessage);
        Assert.Contains("Invalid JSON", result.ErrorMessage);
    }

    [Fact]
    public void Parse_EmptyInput_ReturnsFailed()
    {
        // Arrange
        var json = Array.Empty<byte>();

        // Act
        var result = ParseStage.Parse(json);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Null(result.Node);
        Assert.NotNull(result.ErrorMessage);
    }

    [Fact]
    public void Parse_JsonWithTrailingComma_ReturnsFailed()
    {
        // Arrange
        var json = """{"type": "object",}"""u8.ToArray();

        // Act
        var result = ParseStage.Parse(json);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("Invalid JSON", result.ErrorMessage!);
    }

    [Fact]
    public void Parse_JsonWithComments_ReturnsFailed()
    {
        // Arrange
        var json = """
        {
            "type": "object" // comment
        }
        """u8.ToArray();

        // Act
        var result = ParseStage.Parse(json);

        // Assert
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Parse_ComplexSchema_ReturnsSuccess()
    {
        // Arrange
        var json = """
        {
            "type": "object",
            "properties": {
                "name": {
                    "type": "string",
                    "description": "The name",
                    "minLength": 1
                },
                "age": {
                    "type": "integer",
                    "minimum": 0
                }
            },
            "required": ["name"],
            "additionalProperties": false
        }
        """u8.ToArray();

        // Act
        var result = ParseStage.Parse(json);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Node);

        var obj = Assert.IsType<JsonObject>(result.Node);
        Assert.Equal("object", obj["type"]?.GetValue<string>());
    }

    [Theory]
    [InlineData("true")]
    [InlineData("false")]
    [InlineData("42")]
    [InlineData("\"string\"")]
    [InlineData("[]")]
    public void Parse_PrimitiveJsonValues_ReturnsSuccess(string jsonLiteral)
    {
        // Arrange
        var json = Encoding.UTF8.GetBytes(jsonLiteral);

        // Act
        var result = ParseStage.Parse(json);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Node);
    }
}
