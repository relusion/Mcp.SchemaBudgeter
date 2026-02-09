using System.Text;
using System.Text.Json.Nodes;
using Mcp.SchemaBudgeter.Internal;
using Mcp.SchemaBudgeter.Pipeline;
using Mcp.SchemaBudgeter.Stages;

namespace Mcp.SchemaBudgeter.Tests.Stages;

public class RemoveAnnotationsStageTests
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
    public void Execute_RemovesTitle()
    {
        var json = """{"type": "string", "title": "My Title", "minLength": 1}""";
        var context = CreateContext(json, new SchemaBudgetOptions
        {
            Annotations = new AnnotationRemovalOptions { RemoveTitle = true }
        });

        var stage = new RemoveAnnotationsStage(safeOnly: false);
        var result = stage.Execute(context);

        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        Assert.DoesNotContain("title", output);
        Assert.Contains("type", output);
        Assert.Contains("minLength", output);
    }

    [Fact]
    public void Execute_RemovesExamples()
    {
        var json = """{"type": "string", "examples": ["foo", "bar"]}""";
        var context = CreateContext(json, new SchemaBudgetOptions
        {
            Annotations = new AnnotationRemovalOptions { RemoveExamples = true }
        });

        var stage = new RemoveAnnotationsStage(safeOnly: false);
        var result = stage.Execute(context);

        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        Assert.DoesNotContain("examples", output);
        Assert.Contains("type", output);
    }

    [Fact]
    public void Execute_RemovesComments()
    {
        var json = """{"type": "string", "$comment": "internal note"}""";
        var context = CreateContext(json, new SchemaBudgetOptions
        {
            Annotations = new AnnotationRemovalOptions { RemoveComments = true }
        });

        var stage = new RemoveAnnotationsStage(safeOnly: false);
        var result = stage.Execute(context);

        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        Assert.DoesNotContain("$comment", output);
        Assert.Contains("type", output);
    }

    [Fact]
    public void Execute_RemovesCustomXKeys()
    {
        var json = """{"type": "string", "x-custom": "value", "x_internal": 123}""";
        var context = CreateContext(json, new SchemaBudgetOptions
        {
            Annotations = new AnnotationRemovalOptions { RemoveCustomXKeys = true }
        });

        var stage = new RemoveAnnotationsStage(safeOnly: false);
        var result = stage.Execute(context);

        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        Assert.DoesNotContain("x-custom", output);
        Assert.DoesNotContain("x_internal", output);
        Assert.Contains("type", output);
    }

    [Fact]
    public void Execute_PreservesStructuralKeywords()
    {
        var json = """{"type": "object", "properties": {"name": {"type": "string"}}, "required": ["name"]}""";
        var context = CreateContext(json);

        var stage = new RemoveAnnotationsStage(safeOnly: false);
        var result = stage.Execute(context);

        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        Assert.Contains("type", output);
        Assert.Contains("properties", output);
        Assert.Contains("required", output);
    }

    [Fact]
    public void Execute_PreservesDescription_InSafeMode()
    {
        var json = """{"type": "string", "description": "A description", "title": "Title"}""";
        var context = CreateContext(json, new SchemaBudgetOptions
        {
            Annotations = new AnnotationRemovalOptions
            {
                RemoveTitle = true
            }
        });

        var stage = new RemoveAnnotationsStage(safeOnly: true);
        var result = stage.Execute(context);

        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        Assert.Contains("description", output);
        Assert.DoesNotContain("title", output);
    }

    [Fact]
    public void Execute_RecordsRemovals_InReport()
    {
        var json = """{"type": "string", "title": "Test", "examples": ["a"]}""";
        var context = CreateContext(json, new SchemaBudgetOptions
        {
            Annotations = new AnnotationRemovalOptions
            {
                RemoveTitle = true,
                RemoveExamples = true
            }
        });

        var stage = new RemoveAnnotationsStage(safeOnly: false);
        _ = stage.Execute(context);

        var report = context.Report.Build();
        Assert.Equal(2, report.Changes.Count);
        Assert.All(report.Changes, c => Assert.Equal("KeyRemoved", c.ChangeType));
    }

    [Fact]
    public void Execute_HandlesNestedSchemas()
    {
        var json = """
        {
            "type": "object",
            "title": "Root",
            "properties": {
                "name": {
                    "type": "string",
                    "title": "Name Title",
                    "description": "The name"
                }
            }
        }
        """;
        var context = CreateContext(json, new SchemaBudgetOptions
        {
            Annotations = new AnnotationRemovalOptions { RemoveTitle = true }
        });

        var stage = new RemoveAnnotationsStage(safeOnly: false);
        var result = stage.Execute(context);

        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        Assert.DoesNotContain("title", output);
        Assert.Contains("description", output); // description preserved
    }

    [Fact]
    public void Execute_PreservesExplicitlyPreservedKeys()
    {
        var json = """{"type": "string", "title": "Keep Me", "examples": ["remove"]}""";
        var context = CreateContext(json, new SchemaBudgetOptions
        {
            Annotations = new AnnotationRemovalOptions
            {
                RemoveTitle = true,
                RemoveExamples = true,
                PreserveKeys = new HashSet<string> { "title" }
            }
        });

        var stage = new RemoveAnnotationsStage(safeOnly: false);
        var result = stage.Execute(context);

        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        Assert.Contains("title", output);
        Assert.DoesNotContain("examples", output);
    }
}
