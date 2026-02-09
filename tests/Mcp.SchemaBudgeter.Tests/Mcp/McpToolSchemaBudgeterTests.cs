using Mcp.SchemaBudgeter.Mcp;

namespace Mcp.SchemaBudgeter.Tests.Mcp;

public class McpToolSchemaBudgeterTests
{
    [Fact]
    public void Budget_ProcessesToolArray()
    {
        var toolsJson = """
        [
            {
                "name": "get_user",
                "description": "Gets a user",
                "inputSchema": {
                    "type": "object",
                    "properties": {
                        "id": {"type": "string"}
                    }
                }
            }
        ]
        """;

        var result = McpToolSchemaBudgeter.Budget(toolsJson);

        Assert.True(result.Success);
        Assert.Single(result.ToolResults);
        Assert.Equal("get_user", result.ToolResults[0].Name);
    }

    [Fact]
    public void Budget_HandlesInputSchema()
    {
        var toolsJson = """
        [
            {
                "name": "test_tool",
                "inputSchema": {
                    "type": "string",
                    "title": "Should be removed"
                }
            }
        ]
        """;

        var result = McpToolSchemaBudgeter.Budget(toolsJson, new McpToolsBudgetOptions
        {
            DefaultOptions = new SchemaBudgetOptions
            {
                MaxBudget = 0, // Force all stages to run
                Profile = SchemaBudgetProfile.Safe
            }
        });

        Assert.Single(result.ToolResults);
        Assert.DoesNotContain("title", result.ToolResults[0].Result.OutputJson);
    }

    [Fact]
    public void Budget_HandlesInputUnderscoreSchema()
    {
        var toolsJson = """
        [
            {
                "name": "test_tool",
                "input_schema": {
                    "type": "string",
                    "title": "Should be removed"
                }
            }
        ]
        """;

        var result = McpToolSchemaBudgeter.Budget(toolsJson, new McpToolsBudgetOptions
        {
            DefaultOptions = new SchemaBudgetOptions
            {
                MaxBudget = 0,
                Profile = SchemaBudgetProfile.Safe
            }
        });

        Assert.Single(result.ToolResults);
        Assert.DoesNotContain("title", result.ToolResults[0].Result.OutputJson);
    }

    [Fact]
    public void Budget_SupportsPerToolBudgets()
    {
        var toolsJson = """
        [
            {
                "name": "tool1",
                "inputSchema": {"type": "string"}
            },
            {
                "name": "tool2",
                "inputSchema": {"type": "string"}
            }
        ]
        """;

        var result = McpToolSchemaBudgeter.Budget(toolsJson, new McpToolsBudgetOptions
        {
            DefaultOptions = new SchemaBudgetOptions
            {
                MaxBudget = 1000
            },
            PerToolBudgets = new Dictionary<string, int>
            {
                ["tool1"] = 5, // Very small budget
                ["tool2"] = 1000
            }
        });

        Assert.Equal(2, result.ToolResults.Count);
        // tool1 should be over budget, tool2 should be within budget
        Assert.Equal(BudgetStatus.OverBudget, result.ToolResults[0].Result.Status);
        Assert.Equal(BudgetStatus.Success, result.ToolResults[1].Result.Status);
    }

    [Fact]
    public void Budget_PreservesOtherToolProperties()
    {
        var toolsJson = """
        [
            {
                "name": "my_tool",
                "description": "A tool description",
                "inputSchema": {"type": "string"}
            }
        ]
        """;

        var result = McpToolSchemaBudgeter.Budget(toolsJson);

        Assert.Contains("description", result.OutputJson);
        Assert.Contains("A tool description", result.OutputJson);
    }

    [Fact]
    public void Budget_HandlesToolsWithoutSchema()
    {
        var toolsJson = """
        [
            {
                "name": "no_schema_tool",
                "description": "No schema"
            }
        ]
        """;

        var result = McpToolSchemaBudgeter.Budget(toolsJson);

        // Tool without schema is passed through unchanged
        Assert.Empty(result.ToolResults);
        Assert.Contains("no_schema_tool", result.OutputJson);
    }

    [Fact]
    public void Budget_CalculatesTotalSizes()
    {
        var toolsJson = """
        [
            {
                "name": "tool1",
                "inputSchema": {"type": "string"}
            },
            {
                "name": "tool2",
                "inputSchema": {"type": "number"}
            }
        ]
        """;

        var result = McpToolSchemaBudgeter.Budget(toolsJson);

        Assert.True(result.TotalInputSize > 0);
        Assert.True(result.TotalOutputSize > 0);
    }

    [Fact]
    public void Budget_ReturnsEmptyResults_ForInvalidJson()
    {
        var toolsJson = "not valid json";

        var result = McpToolSchemaBudgeter.Budget(toolsJson);

        Assert.Empty(result.ToolResults);
    }

    [Fact]
    public void Budget_ReturnsEmptyResults_ForNonArrayJson()
    {
        var toolsJson = """{"notAnArray": true}""";

        var result = McpToolSchemaBudgeter.Budget(toolsJson);

        Assert.Empty(result.ToolResults);
    }

    [Fact]
    public void Budget_OutputIsDeterministic()
    {
        var toolsJson = """
        [
            {
                "name": "test",
                "inputSchema": {"b": {"type": "string"}, "a": {"type": "number"}}
            }
        ]
        """;

        var result1 = McpToolSchemaBudgeter.Budget(toolsJson);
        var result2 = McpToolSchemaBudgeter.Budget(toolsJson);

        Assert.True(result1.OutputUtf8Json.Span.SequenceEqual(result2.OutputUtf8Json.Span));
    }

    [Fact]
    public void Budget_NullInput_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            McpToolSchemaBudgeter.Budget((string)null!));
    }
}
