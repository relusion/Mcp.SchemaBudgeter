using System.Text;
using System.Text.Json.Nodes;

namespace Mcp.SchemaBudgeter.Tests.EdgeCases;

/// <summary>
/// Tests for edge cases and boundary conditions.
/// </summary>
public class EdgeCaseTests
{
    [Fact]
    public void Budget_EmptyObject_ReturnsValidResult()
    {
        var schema = "{}";

        var result = SchemaBudgeter.Budget(schema);

        Assert.Equal(BudgetStatus.Success, result.Status);
        Assert.Equal("{}", result.OutputJson);
    }

    [Fact]
    public void Budget_BooleanSchemaTrue_ReturnsValidResult()
    {
        var schema = "true";

        var result = SchemaBudgeter.Budget(schema);

        Assert.Equal(BudgetStatus.Success, result.Status);
        Assert.Equal("true", result.OutputJson);
    }

    [Fact]
    public void Budget_BooleanSchemaFalse_ReturnsValidResult()
    {
        var schema = "false";

        var result = SchemaBudgeter.Budget(schema);

        Assert.Equal(BudgetStatus.Success, result.Status);
        Assert.Equal("false", result.OutputJson);
    }

    [Fact]
    public void Budget_UnicodeInDescriptions_PreservesCorrectly()
    {
        var schema = """
        {
            "type": "string",
            "description": "Unicode test: 日本語 中文 한국어 emoji: 🎉"
        }
        """;

        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 10000,
            Profile = SchemaBudgetProfile.Safe
        });

        // Parse the output to verify semantic content (Utf8JsonWriter may escape Unicode)
        var parsed = JsonNode.Parse(result.OutputJson)!;
        var description = parsed["description"]?.GetValue<string>();

        Assert.NotNull(description);
        Assert.Contains("日本語", description);
        Assert.Contains("中文", description);
        Assert.Contains("한국어", description);
        Assert.Contains("🎉", description);
    }

    [Fact]
    public void Budget_VeryLongDescription_TruncatesCorrectly()
    {
        var longDescription = new string('x', 1000);
        var schema = $$"""
        {
            "type": "string",
            "description": "{{longDescription}}"
        }
        """;

        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 0,
            Profile = SchemaBudgetProfile.Balanced,
            Description = new DescriptionBudgetOptions
            {
                MaxChars = 100,
                KeepRootDescription = false
            }
        });

        var parsed = JsonNode.Parse(result.OutputJson)!;
        var desc = parsed["description"]?.GetValue<string>();

        Assert.NotNull(desc);
        Assert.True(desc.Length <= 100);
    }

    [Fact]
    public void Budget_MaximumNestingDepth_HandlesCorrectly()
    {
        // Build deeply nested schema - 20 levels is sufficient to test deep nesting
        const int depth = 20;
        var sb = new StringBuilder();
        sb.Append("{\"type\":\"object\",\"properties\":{\"level0\":");
        for (var i = 1; i <= depth; i++)
        {
            sb.Append($"{{\"type\":\"object\",\"properties\":{{\"level{i}\":");
        }
        sb.Append("{\"type\":\"string\"}");
        // Close all the nested objects: (depth + 1) levels * 2 braces each
        for (var i = 0; i <= depth; i++)
        {
            sb.Append("}}");
        }
        // No extra brace needed - the loop closes all levels

        var schema = sb.ToString();

        var result = SchemaBudgeter.Budget(schema);

        Assert.Equal(BudgetStatus.Success, result.Status);
    }

    [Fact]
    public void Budget_LargeEnum_PreservesAllValues()
    {
        var enumValues = string.Join(",", Enumerable.Range(1, 100).Select(i => $"\"value{i}\""));
        var schema = $$"""
        {
            "type": "string",
            "enum": [{{enumValues}}]
        }
        """;

        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 0,
            Profile = SchemaBudgetProfile.Aggressive
        });

        // All enum values should be preserved
        for (var i = 1; i <= 100; i++)
        {
            Assert.Contains($"\"value{i}\"", result.OutputJson);
        }
    }

    [Fact]
    public void Budget_SpecialCharactersInPropertyNames_PreservesCorrectly()
    {
        var schema = """
        {
            "type": "object",
            "properties": {
                "normal": {"type": "string"},
                "with-dash": {"type": "string"},
                "with.dot": {"type": "string"},
                "with space": {"type": "string"},
                "with/slash": {"type": "string"}
            }
        }
        """;

        var result = SchemaBudgeter.Budget(schema);

        Assert.Contains("\"with-dash\"", result.OutputJson);
        Assert.Contains("\"with.dot\"", result.OutputJson);
        Assert.Contains("\"with space\"", result.OutputJson);
        Assert.Contains("\"with/slash\"", result.OutputJson);
    }

    [Fact]
    public void Budget_NumericPropertyValues_PreservesCorrectly()
    {
        var schema = """
        {
            "type": "number",
            "minimum": -999999999999,
            "maximum": 999999999999,
            "multipleOf": 0.001
        }
        """;

        var result = SchemaBudgeter.Budget(schema);

        Assert.Contains("-999999999999", result.OutputJson);
        Assert.Contains("999999999999", result.OutputJson);
        Assert.Contains("0.001", result.OutputJson);
    }

    [Fact]
    public void Budget_NullValuesInSchema_HandlesCorrectly()
    {
        var schema = """
        {
            "type": "object",
            "properties": {
                "nullable": {
                    "type": ["string", "null"],
                    "default": null
                }
            }
        }
        """;

        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 10000,
            Profile = SchemaBudgetProfile.Safe
        });

        Assert.Contains("null", result.OutputJson);
    }

    [Fact]
    public void Budget_RefAndDefs_PreservesCorrectly()
    {
        var schema = """
        {
            "type": "object",
            "$defs": {
                "address": {
                    "type": "object",
                    "properties": {
                        "street": {"type": "string"},
                        "city": {"type": "string"}
                    }
                }
            },
            "properties": {
                "homeAddress": {"$ref": "#/$defs/address"},
                "workAddress": {"$ref": "#/$defs/address"}
            }
        }
        """;

        var result = SchemaBudgeter.Budget(schema);

        Assert.Contains("\"$defs\"", result.OutputJson);
        Assert.Contains("\"$ref\"", result.OutputJson);
        Assert.Contains("\"address\"", result.OutputJson);
    }

    [Fact]
    public void Budget_EmptyArray_PreservesCorrectly()
    {
        var schema = """
        {
            "type": "array",
            "items": {},
            "minItems": 0
        }
        """;

        var result = SchemaBudgeter.Budget(schema);

        Assert.Contains("\"items\":{}", result.OutputJson);
    }

    [Fact]
    public void Budget_AllOfWithMultipleSchemas_PreservesCorrectly()
    {
        var schema = """
        {
            "allOf": [
                {"type": "object", "properties": {"a": {"type": "string"}}},
                {"required": ["a"]}
            ]
        }
        """;

        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 10000,
            Profile = SchemaBudgetProfile.Safe
        });

        // Multi-element allOf should NOT be flattened
        Assert.Contains("\"allOf\"", result.OutputJson);
    }

    [Fact]
    public void Budget_ConstValue_PreservesCorrectly()
    {
        var schema = """
        {
            "type": "string",
            "const": "fixed-value"
        }
        """;

        var result = SchemaBudgeter.Budget(schema);

        Assert.Contains("\"const\":\"fixed-value\"", result.OutputJson);
    }

    [Fact]
    public void Budget_PatternProperties_PreservesCorrectly()
    {
        var schema = """
        {
            "type": "object",
            "patternProperties": {
                "^x-": {"type": "string"}
            }
        }
        """;

        var result = SchemaBudgeter.Budget(schema);

        Assert.Contains("\"patternProperties\"", result.OutputJson);
        Assert.Contains("\"^x-\"", result.OutputJson);
    }

    [Fact]
    public void Budget_IfThenElse_PreservesCorrectly()
    {
        var schema = """
        {
            "type": "object",
            "if": {"properties": {"type": {"const": "A"}}},
            "then": {"properties": {"a": {"type": "string"}}},
            "else": {"properties": {"b": {"type": "number"}}}
        }
        """;

        var result = SchemaBudgeter.Budget(schema);

        Assert.Contains("\"if\"", result.OutputJson);
        Assert.Contains("\"then\"", result.OutputJson);
        Assert.Contains("\"else\"", result.OutputJson);
    }
}
