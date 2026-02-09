using System.Text;
using System.Text.Json.Nodes;
using Mcp.SchemaBudgeter.Internal;
using Mcp.SchemaBudgeter.Pipeline;
using Mcp.SchemaBudgeter.Stages;

namespace Mcp.SchemaBudgeter.Tests.Stages;

public class RemoveDeepContentStageTests
{
    private static StageContext CreateContext(string json, SchemaBudgetOptions? options = null)
    {
        var utf8 = Encoding.UTF8.GetBytes(json);
        var node = JsonNode.Parse(json)!;
        return new StageContext(
            node,
            utf8,
            options ?? SchemaBudgetOptions.Default,
            utf8,
            new ChangeReportBuilder());
    }

    [Fact]
    public void Execute_RemovesDeepDescriptions()
    {
        // Depth is counted by JSON object nesting:
        // Root (0) -> properties (1) -> level1 (2) -> properties (3) -> level2 (4) -> ...
        // With maxDepth: 3, descriptions at depth > 3 are removed
        var json = """
        {
            "type": "object",
            "description": "Root description",
            "properties": {
                "level1": {
                    "type": "object",
                    "description": "Level 1 description",
                    "properties": {
                        "level2": {
                            "type": "string",
                            "description": "Level 2 description (at depth 4, will be removed)"
                        }
                    }
                }
            }
        }
        """;
        var context = CreateContext(json);

        // maxDepth: 3 means depth 0,1,2,3 are kept; depth 4+ removed
        var stage = new RemoveDeepContentStage(maxDepth: 3);
        var result = stage.Execute(context);

        Assert.True(result.Applied);
        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        var parsed = JsonNode.Parse(output)!;

        // Root (depth 0), level1 (depth 2) descriptions should be kept
        Assert.NotNull(parsed["description"]);
        Assert.NotNull(parsed["properties"]?["level1"]?["description"]);

        // level2 (depth 4) description should be removed
        var level2 = parsed["properties"]?["level1"]?["properties"]?["level2"];
        Assert.NotNull(level2);
        Assert.Null(level2["description"]);
    }

    [Fact]
    public void Execute_RemovesDeepDefaults()
    {
        var json = """
        {
            "type": "object",
            "properties": {
                "level1": {
                    "type": "object",
                    "properties": {
                        "level2": {
                            "type": "string",
                            "default": "deep default"
                        }
                    }
                }
            }
        }
        """;
        var context = CreateContext(json);

        // level2.default is at depth 4
        var stage = new RemoveDeepContentStage(maxDepth: 3);
        var result = stage.Execute(context);

        Assert.True(result.Applied);
        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        var parsed = JsonNode.Parse(output)!;

        var level2 = parsed["properties"]?["level1"]?["properties"]?["level2"];
        Assert.NotNull(level2);
        Assert.Null(level2["default"]);
    }

    [Fact]
    public void Execute_RemovesDeepExamples()
    {
        var json = """
        {
            "type": "object",
            "properties": {
                "level1": {
                    "type": "object",
                    "properties": {
                        "level2": {
                            "type": "string",
                            "examples": ["example1", "example2"]
                        }
                    }
                }
            }
        }
        """;
        var context = CreateContext(json);

        var stage = new RemoveDeepContentStage(maxDepth: 3);
        var result = stage.Execute(context);

        Assert.True(result.Applied);
        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        var parsed = JsonNode.Parse(output)!;

        var level2 = parsed["properties"]?["level1"]?["properties"]?["level2"];
        Assert.NotNull(level2);
        Assert.Null(level2["examples"]);
    }

    [Fact]
    public void Execute_PreservesStructuralKeys_AtAllDepths()
    {
        var json = """
        {
            "type": "object",
            "properties": {
                "level1": {
                    "type": "object",
                    "properties": {
                        "level2": {
                            "type": "string",
                            "minLength": 1
                        }
                    }
                }
            }
        }
        """;
        var context = CreateContext(json);

        var stage = new RemoveDeepContentStage(maxDepth: 3);
        var result = stage.Execute(context);

        // No changes expected since there are no deep annotations to remove
        Assert.False(result.Applied);

        // Structural keys should still be present
        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        var parsed = JsonNode.Parse(output)!;
        var level2 = parsed["properties"]?["level1"]?["properties"]?["level2"];
        Assert.Equal(1, level2?["minLength"]?.GetValue<int>());
    }

    [Fact]
    public void Execute_RecordsRemovals_InReport()
    {
        var json = """
        {
            "type": "object",
            "properties": {
                "level1": {
                    "type": "object",
                    "properties": {
                        "level2": {
                            "type": "string",
                            "description": "Deep description"
                        }
                    }
                }
            }
        }
        """;
        var context = CreateContext(json);

        var stage = new RemoveDeepContentStage(maxDepth: 3);
        _ = stage.Execute(context);

        var report = context.Report.Build();
        Assert.Contains(report.Changes, c => c.ChangeType == "StringTruncated");
    }

    [Fact]
    public void Execute_RespectsConfiguredMaxDepth()
    {
        var json = """
        {
            "type": "object",
            "description": "Root",
            "properties": {
                "level1": {
                    "type": "string",
                    "description": "Level 1 description"
                }
            }
        }
        """;
        var context = CreateContext(json);

        // maxDepth: 1 means only depth 0 and 1 are kept
        // Root description is at depth 0: kept
        // level1 description is at depth 2 (root->properties->level1): removed
        var stage = new RemoveDeepContentStage(maxDepth: 1);
        var result = stage.Execute(context);

        Assert.True(result.Applied);
        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        var parsed = JsonNode.Parse(output)!;

        Assert.NotNull(parsed["description"]);
        Assert.Null(parsed["properties"]?["level1"]?["description"]);
    }

    [Fact]
    public void Execute_KeepsShallowContent()
    {
        var json = """
        {
            "type": "string",
            "description": "A shallow description",
            "default": "default value",
            "examples": ["example"]
        }
        """;
        var context = CreateContext(json);

        var stage = new RemoveDeepContentStage(maxDepth: 2);
        var result = stage.Execute(context);

        // All content is at depth 0, so nothing removed
        Assert.False(result.Applied);
    }
}
