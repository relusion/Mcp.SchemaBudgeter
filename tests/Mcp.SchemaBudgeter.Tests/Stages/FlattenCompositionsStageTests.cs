using System.Text;
using System.Text.Json.Nodes;
using Mcp.SchemaBudgeter.Internal;
using Mcp.SchemaBudgeter.Pipeline;
using Mcp.SchemaBudgeter.Stages;

namespace Mcp.SchemaBudgeter.Tests.Stages;

public class FlattenCompositionsStageTests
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
    public void Execute_FlattensSingleElementAnyOf()
    {
        var json = """
        {
            "anyOf": [
                {"type": "string"}
            ]
        }
        """;
        var context = CreateContext(json);

        var stage = new FlattenCompositionsStage();
        var result = stage.Execute(context);

        Assert.True(result.Applied);
        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        var parsed = JsonNode.Parse(output)!;
        Assert.Equal("string", parsed["type"]?.GetValue<string>());
        Assert.Null(parsed["anyOf"]);
    }

    [Fact]
    public void Execute_FlattensSingleElementOneOf()
    {
        var json = """
        {
            "oneOf": [
                {"type": "number"}
            ]
        }
        """;
        var context = CreateContext(json);

        var stage = new FlattenCompositionsStage();
        var result = stage.Execute(context);

        Assert.True(result.Applied);
        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        var parsed = JsonNode.Parse(output)!;
        Assert.Equal("number", parsed["type"]?.GetValue<string>());
        Assert.Null(parsed["oneOf"]);
    }

    [Fact]
    public void Execute_FlattensSingleElementAllOf()
    {
        var json = """
        {
            "allOf": [
                {"type": "boolean"}
            ]
        }
        """;
        var context = CreateContext(json);

        var stage = new FlattenCompositionsStage();
        var result = stage.Execute(context);

        Assert.True(result.Applied);
        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        var parsed = JsonNode.Parse(output)!;
        Assert.Equal("boolean", parsed["type"]?.GetValue<string>());
        Assert.Null(parsed["allOf"]);
    }

    [Fact]
    public void Execute_DoesNotFlattenMultipleElements()
    {
        var json = """
        {
            "anyOf": [
                {"type": "string"},
                {"type": "number"}
            ]
        }
        """;
        var context = CreateContext(json);

        var stage = new FlattenCompositionsStage();
        var result = stage.Execute(context);

        Assert.False(result.Applied);
    }

    [Fact]
    public void Execute_DoesNotFlatten_WhenWrapperHasStructuralKeys()
    {
        var json = """
        {
            "type": "object",
            "anyOf": [
                {"properties": {"name": {"type": "string"}}}
            ]
        }
        """;
        var context = CreateContext(json);

        var stage = new FlattenCompositionsStage();
        var result = stage.Execute(context);

        Assert.False(result.Applied);
    }

    [Fact]
    public void Execute_Flattens_WhenWrapperHasOnlyAnnotationKeys()
    {
        var json = """
        {
            "description": "A wrapper",
            "anyOf": [
                {"type": "string"}
            ]
        }
        """;
        var context = CreateContext(json);

        var stage = new FlattenCompositionsStage();
        var result = stage.Execute(context);

        Assert.True(result.Applied);
        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        var parsed = JsonNode.Parse(output)!;
        Assert.Equal("string", parsed["type"]?.GetValue<string>());
        // The description from wrapper is merged
        Assert.Equal("A wrapper", parsed["description"]?.GetValue<string>());
    }

    [Fact]
    public void Execute_FlattensNestedCompositions()
    {
        var json = """
        {
            "type": "object",
            "properties": {
                "field": {
                    "anyOf": [
                        {"type": "integer"}
                    ]
                }
            }
        }
        """;
        var context = CreateContext(json);

        var stage = new FlattenCompositionsStage();
        var result = stage.Execute(context);

        Assert.True(result.Applied);
        var output = Encoding.UTF8.GetString(result.OutputUtf8.Span);
        var parsed = JsonNode.Parse(output)!;
        var field = parsed["properties"]?["field"];
        Assert.Equal("integer", field?["type"]?.GetValue<string>());
        Assert.Null(field?["anyOf"]);
    }

    [Fact]
    public void Execute_RecordsFlattening_InReport()
    {
        var json = """
        {
            "oneOf": [
                {"type": "string"}
            ]
        }
        """;
        var context = CreateContext(json);

        var stage = new FlattenCompositionsStage();
        _ = stage.Execute(context);

        var report = context.Report.Build();
        Assert.Single(report.Changes);
        Assert.Equal("CompositionFlattened", report.Changes[0].ChangeType);
    }
}
