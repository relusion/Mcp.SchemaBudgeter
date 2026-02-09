using System.Text;
using System.Text.Json.Nodes;
using Mcp.SchemaBudgeter.Serialization;

namespace Mcp.SchemaBudgeter.Tests.Serialization;

public class CanonicalJsonWriterTests
{
    [Fact]
    public void Write_EmptyObject_ProducesMinifiedOutput()
    {
        // Arrange
        var writer = new CanonicalJsonWriter();
        var node = new JsonObject();

        // Act
        var bytes = writer.Write(node);
        var result = Encoding.UTF8.GetString(bytes);

        // Assert
        Assert.Equal("{}", result);
    }

    [Fact]
    public void Write_SortsKeysLexicographically()
    {
        // Arrange
        var writer = new CanonicalJsonWriter();
        var node = new JsonObject
        {
            ["zebra"] = "z",
            ["apple"] = "a",
            ["mango"] = "m"
        };

        // Act
        var bytes = writer.Write(node);
        var result = Encoding.UTF8.GetString(bytes);

        // Assert
        // Keys should be sorted: apple, mango, zebra
        Assert.Equal("""{"apple":"a","mango":"m","zebra":"z"}""", result);
    }

    [Fact]
    public void Write_NestedObjects_SortsKeysAtAllLevels()
    {
        // Arrange
        var writer = new CanonicalJsonWriter();
        var node = new JsonObject
        {
            ["z"] = new JsonObject
            {
                ["b"] = 2,
                ["a"] = 1
            },
            ["a"] = new JsonObject
            {
                ["y"] = 25,
                ["x"] = 24
            }
        };

        // Act
        var bytes = writer.Write(node);
        var result = Encoding.UTF8.GetString(bytes);

        // Assert
        Assert.Equal("""{"a":{"x":24,"y":25},"z":{"a":1,"b":2}}""", result);
    }

    [Fact]
    public void Write_ArrayPreservesOrder()
    {
        // Arrange
        var writer = new CanonicalJsonWriter();
        var node = new JsonArray { 3, 1, 2 };

        // Act
        var bytes = writer.Write(node);
        var result = Encoding.UTF8.GetString(bytes);

        // Assert
        // Array order must be preserved
        Assert.Equal("[3,1,2]", result);
    }

    [Fact]
    public void Write_DeterministicOutput_IdenticalBytesOnMultipleCalls()
    {
        // Arrange
        var json = """
        {
            "type": "object",
            "properties": {
                "name": { "type": "string" },
                "age": { "type": "integer" }
            }
        }
        """;
        var node = JsonNode.Parse(json)!;

        // Act
        var writer1 = new CanonicalJsonWriter();
        var writer2 = new CanonicalJsonWriter();
        var bytes1 = writer1.Write(node);
        var bytes2 = writer2.Write(node);

        // Assert - identical bytes
        Assert.Equal(bytes1, bytes2);
    }

    [Fact]
    public void Write_NullValue_ProducesNullLiteral()
    {
        // Arrange
        var writer = new CanonicalJsonWriter();

        // Act
        var bytes = writer.Write(null);
        var result = Encoding.UTF8.GetString(bytes);

        // Assert
        Assert.Equal("null", result);
    }

    [Fact]
    public void Write_BooleanValues_ProducesCorrectLiterals()
    {
        // Arrange
        var writer = new CanonicalJsonWriter();
        var nodeTrue = JsonValue.Create(true);
        var nodeFalse = JsonValue.Create(false);

        // Act
        var bytesTrue = writer.Write(nodeTrue);
        var bytesFalse = writer.Write(nodeFalse);

        // Assert
        Assert.Equal("true", Encoding.UTF8.GetString(bytesTrue));
        Assert.Equal("false", Encoding.UTF8.GetString(bytesFalse));
    }

    [Fact]
    public void Write_StringWithSpecialChars_EscapesCorrectly()
    {
        // Arrange
        var writer = new CanonicalJsonWriter();
        var node = new JsonObject
        {
            ["text"] = "Hello\nWorld\t\"quoted\""
        };

        // Act
        var bytes = writer.Write(node);
        var result = Encoding.UTF8.GetString(bytes);

        // Assert - should have escaped newline and tab (these are always \n and \t)
        Assert.Contains("\\n", result);
        Assert.Contains("\\t", result);
        // Quote escaping may be \" or \u0022 - both are valid JSON
        Assert.True(result.Contains("\\\"") || result.Contains("\\u0022"),
            "Expected escaped quote (either \\\" or \\u0022)");
    }

    [Fact]
    public void Write_UnicodeStrings_ProducesValidJson()
    {
        // Arrange
        var writer = new CanonicalJsonWriter();
        var node = new JsonObject
        {
            ["greeting"] = "Hello, 世界!"
        };

        // Act
        var bytes = writer.Write(node);
        var result = Encoding.UTF8.GetString(bytes);

        // Assert - the output should be valid JSON that can be parsed back
        var parsed = JsonNode.Parse(result)!;
        var greetingValue = parsed["greeting"]!.GetValue<string>();
        Assert.Equal("Hello, 世界!", greetingValue);
    }

    [Fact]
    public void Write_NumberValues_ProducesCorrectFormat()
    {
        // Arrange
        var writer = new CanonicalJsonWriter();
        var node = new JsonObject
        {
            ["integer"] = 42,
            ["negative"] = -123,
            ["zero"] = 0
        };

        // Act
        var bytes = writer.Write(node);
        var result = Encoding.UTF8.GetString(bytes);

        // Assert
        Assert.Contains("42", result);
        Assert.Contains("-123", result);
    }

    [Fact]
    public void Write_ComplexSchema_ProducesDeterministicOutput()
    {
        // Arrange - simulate a JSON schema
        var schema = new JsonObject
        {
            ["type"] = "object",
            ["$schema"] = "https://json-schema.org/draft/2020-12/schema",
            ["properties"] = new JsonObject
            {
                ["firstName"] = new JsonObject
                {
                    ["type"] = "string",
                    ["description"] = "The person's first name."
                },
                ["lastName"] = new JsonObject
                {
                    ["type"] = "string"
                },
                ["age"] = new JsonObject
                {
                    ["type"] = "integer",
                    ["minimum"] = 0,
                    ["description"] = "Age in years"
                }
            },
            ["required"] = new JsonArray { "firstName", "lastName" }
        };

        // Act
        var writer1 = new CanonicalJsonWriter();
        var writer2 = new CanonicalJsonWriter();
        var bytes1 = writer1.Write(schema);
        var bytes2 = writer2.Write(schema);

        // Assert - identical bytes on multiple calls
        Assert.Equal(bytes1, bytes2);

        // Verify root-level key ordering in output
        var result = Encoding.UTF8.GetString(bytes1);

        // Find the root-level keys by looking for them at the start of the JSON
        // Root keys should be: $schema, properties, required, type (lexicographic order)
        var schemaIndex = result.IndexOf("\"$schema\"", StringComparison.Ordinal);
        var propertiesIndex = result.IndexOf("\"properties\"", StringComparison.Ordinal);
        var requiredIndex = result.IndexOf("\"required\"", StringComparison.Ordinal);

        // $ comes before p, which comes before r
        Assert.True(schemaIndex < propertiesIndex, $"$schema should come before properties. Actual: {result}");
        Assert.True(propertiesIndex < requiredIndex, $"properties should come before required. Actual: {result}");

        // "type" at root level comes after "required" (t > r)
        // We need to find the root-level "type" which appears after "required"
        var typeAfterRequired = result.IndexOf("\"type\"", requiredIndex, StringComparison.Ordinal);
        Assert.True(typeAfterRequired > requiredIndex, "root type should come after required");
    }

    [Fact]
    public void Write_MixedArray_PreservesElementOrder()
    {
        // Arrange
        var writer = new CanonicalJsonWriter();
        var node = new JsonArray
        {
            "string",
            42,
            true,
            null,
            new JsonObject { ["key"] = "value" }
        };

        // Act
        var bytes = writer.Write(node);
        var result = Encoding.UTF8.GetString(bytes);

        // Assert
        Assert.Equal("""["string",42,true,null,{"key":"value"}]""", result);
    }

    [Fact]
    public void Write_DifferentKeyOrderInput_ProducesSameOutput()
    {
        // Arrange - same logical content, different insertion order
        var node1 = new JsonObject
        {
            ["a"] = 1,
            ["b"] = 2,
            ["c"] = 3
        };

        var node2 = new JsonObject
        {
            ["c"] = 3,
            ["a"] = 1,
            ["b"] = 2
        };

        // Act
        var writer = new CanonicalJsonWriter();
        var bytes1 = writer.Write(node1);
        var bytes2 = writer.Write(node2);

        // Assert - canonical writer produces identical output regardless of insertion order
        Assert.Equal(bytes1, bytes2);
    }

    [Fact]
    public void Write_ParsedJsonWithWhitespace_ProducesMinified()
    {
        // Arrange
        var jsonWithWhitespace = """
        {
            "type"   :    "object",
            "properties"    :   {
                "name"   :   {
                    "type"   :  "string"
                }
            }
        }
        """;
        var node = JsonNode.Parse(jsonWithWhitespace)!;

        // Act
        var writer = new CanonicalJsonWriter();
        var bytes = writer.Write(node);
        var result = Encoding.UTF8.GetString(bytes);

        // Assert - no unnecessary whitespace
        Assert.DoesNotContain("\n", result);
        Assert.DoesNotContain("  ", result);
        Assert.DoesNotContain(" :", result);
        Assert.DoesNotContain(": ", result);
    }
}
