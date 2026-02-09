using System.Text;
using System.Text.Json.Nodes;
using Mcp.SchemaBudgeter.Internal;
using Mcp.SchemaBudgeter.Pipeline;
using Mcp.SchemaBudgeter.Stages;

namespace Mcp.SchemaBudgeter.Tests.Stages;

public class TrimDescriptionsStageTests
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
    public void Execute_ExtractsFirstSentence()
    {
        var json = """{"type": "string", "description": "This is the first sentence. This is the second."}""";
        var context = CreateContext(json, new SchemaBudgetOptions
        {
            Description = new DescriptionBudgetOptions
            {
                Strategy = DescriptionStrategy.FirstSentence,
                MaxChars = 200,
                KeepRootDescription = false
            }
        });

        var stage = new TrimDescriptionsStage(DescriptionStrategy.FirstSentence);
        var result = stage.Execute(context);

        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        var parsed = JsonNode.Parse(output)!;
        var description = parsed["description"]!.GetValue<string>();
        Assert.Equal("This is the first sentence.", description);
    }

    [Fact]
    public void Execute_TruncatesAtWordBoundary()
    {
        var json = """{"type": "string", "description": "This is a long description without sentence terminators"}""";
        var context = CreateContext(json, new SchemaBudgetOptions
        {
            Description = new DescriptionBudgetOptions
            {
                Strategy = DescriptionStrategy.Truncate,
                MaxChars = 20,
                KeepRootDescription = false
            }
        });

        var stage = new TrimDescriptionsStage(DescriptionStrategy.Truncate);
        var result = stage.Execute(context);

        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        var parsed = JsonNode.Parse(output)!;
        var description = parsed["description"]!.GetValue<string>();
        Assert.True(description.Length <= 20);
    }

    [Fact]
    public void Execute_RemovesDescription_WithRemoveStrategy()
    {
        var json = """{"type": "string", "description": "This will be removed"}""";
        var context = CreateContext(json, new SchemaBudgetOptions
        {
            Description = new DescriptionBudgetOptions
            {
                Strategy = DescriptionStrategy.Remove
            }
        });

        var stage = new TrimDescriptionsStage(DescriptionStrategy.Remove);
        var result = stage.Execute(context);

        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        Assert.DoesNotContain("description", output);
    }

    [Fact]
    public void Execute_KeepsDescription_WithKeepStrategy()
    {
        var json = """{"type": "string", "description": "This will be kept as-is."}""";
        var context = CreateContext(json, new SchemaBudgetOptions
        {
            Description = new DescriptionBudgetOptions
            {
                Strategy = DescriptionStrategy.Keep
            }
        });

        var stage = new TrimDescriptionsStage(DescriptionStrategy.Keep);
        var result = stage.Execute(context);

        Assert.False(result.Applied);
        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        Assert.Contains("This will be kept as-is.", output);
    }

    [Fact]
    public void Execute_RemovesDeepDescriptions_BeyondMaxDepth()
    {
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
                            "type": "object",
                            "description": "Level 2 description",
                            "properties": {
                                "level3": {
                                    "type": "string",
                                    "description": "Level 3 description"
                                }
                            }
                        }
                    }
                }
            }
        }
        """;
        var context = CreateContext(json, new SchemaBudgetOptions
        {
            Description = new DescriptionBudgetOptions
            {
                Strategy = DescriptionStrategy.FirstSentence,
                MaxDepthToKeep = 2,
                KeepRootDescription = false
            }
        });

        var stage = new TrimDescriptionsStage(DescriptionStrategy.FirstSentence);
        var result = stage.Execute(context);

        // Deeper descriptions should be removed
        var report = context.Report.Build();
        Assert.True(report.Changes.Count > 0);
    }

    [Fact]
    public void Execute_RecordsTruncations_InReport()
    {
        var json = """{"type": "string", "description": "First sentence. Second sentence."}""";
        var context = CreateContext(json, new SchemaBudgetOptions
        {
            Description = new DescriptionBudgetOptions
            {
                Strategy = DescriptionStrategy.FirstSentence,
                MaxChars = 200,
                KeepRootDescription = false
            }
        });

        var stage = new TrimDescriptionsStage(DescriptionStrategy.FirstSentence);
        _ = stage.Execute(context);

        var report = context.Report.Build();
        Assert.Single(report.Changes);
        Assert.Equal("StringTruncated", report.Changes[0].ChangeType);
    }

    [Fact]
    public void Execute_HandlesNestedDescriptions()
    {
        var json = """
        {
            "type": "object",
            "description": "Root object. More details.",
            "properties": {
                "name": {
                    "type": "string",
                    "description": "The name field. Extra info."
                }
            }
        }
        """;
        var context = CreateContext(json, new SchemaBudgetOptions
        {
            Description = new DescriptionBudgetOptions
            {
                Strategy = DescriptionStrategy.FirstSentence,
                MaxChars = 200,
                KeepRootDescription = false
            }
        });

        var stage = new TrimDescriptionsStage(DescriptionStrategy.FirstSentence);
        var result = stage.Execute(context);

        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        var parsed = JsonNode.Parse(output)!;

        var rootDesc = parsed["description"]!.GetValue<string>();
        Assert.Equal("Root object.", rootDesc);

        var nameDesc = parsed["properties"]!["name"]!["description"]!.GetValue<string>();
        Assert.Equal("The name field.", nameDesc);
    }
}
