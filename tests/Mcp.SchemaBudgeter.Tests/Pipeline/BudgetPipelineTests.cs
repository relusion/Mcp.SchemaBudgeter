using System.Text;
using System.Text.Json.Nodes;
using Mcp.SchemaBudgeter.Pipeline;
using Mcp.SchemaBudgeter.Stages;

namespace Mcp.SchemaBudgeter.Tests.Pipeline;

public class BudgetPipelineTests
{
    [Fact]
    public void Execute_ExitsEarly_WhenBudgetAchieved()
    {
        // Large schema that exceeds budget initially but gets reduced
        var json = """
        {
            "type": "string",
            "title": "A title that will be removed",
            "description": "A very long description. Second sentence here.",
            "$comment": "This will be removed"
        }
        """;
        var utf8 = Encoding.UTF8.GetBytes(json);
        var node = JsonNode.Parse(json)!;

        // Set a budget that will be met after annotation removal
        var options = new SchemaBudgetOptions
        {
            MaxBudget = 100,
            Profile = SchemaBudgetProfile.Balanced
        };

        var pipeline = ProfilePipelines.Create(SchemaBudgetProfile.Balanced);
        var result = pipeline.Execute(node, utf8, options);

        // Should have exited early
        Assert.NotNull(result.Report.EarlyExitStage);
    }

    [Fact]
    public void MeasureSize_ReturnsUtf8Bytes_ByDefault()
    {
        var utf8 = Encoding.UTF8.GetBytes("hello");
        var options = new SchemaBudgetOptions
        {
            Metric = BudgetMetric.Utf8Bytes
        };

        var size = BudgetPipeline.MeasureSize(utf8, options);

        Assert.Equal(5, size);
    }

    [Fact]
    public void MeasureSize_ReturnsCharCount_ForCharsMetric()
    {
        // Unicode string: emoji takes 4 UTF-8 bytes but is 2 UTF-16 code units (1 char in .NET)
        var emoji = "\U0001F600"; // Grinning face emoji
        var utf8 = Encoding.UTF8.GetBytes(emoji);
        var options = new SchemaBudgetOptions
        {
            Metric = BudgetMetric.Chars
        };

        var size = BudgetPipeline.MeasureSize(utf8, options);

        // The emoji is represented as a surrogate pair in UTF-16
        Assert.Equal(2, size);
    }

    [Fact]
    public void MeasureSize_ReturnsEstimatedTokens_ForTokensMetric()
    {
        var utf8 = Encoding.UTF8.GetBytes("hello world"); // 11 bytes
        var options = new SchemaBudgetOptions
        {
            Metric = BudgetMetric.EstimatedTokens
        };

        var size = BudgetPipeline.MeasureSize(utf8, options);

        // ceil(11/4) = 3
        Assert.Equal(3, size);
    }

    [Fact]
    public void MeasureSize_UsesCustomTokenEstimator()
    {
        var utf8 = Encoding.UTF8.GetBytes("hello world");
        var options = new SchemaBudgetOptions
        {
            Metric = BudgetMetric.EstimatedTokens,
            TokenEstimator = new MockTokenEstimator(42)
        };

        var size = BudgetPipeline.MeasureSize(utf8, options);

        Assert.Equal(42, size);
    }

    [Fact]
    public void Execute_RecordsAllStages_InReport()
    {
        // Use a larger schema that needs all stages to run
        var json = """
        {
            "type": "object",
            "description": "A description. More text here.",
            "properties": {
                "name": {
                    "type": "string",
                    "description": "Name field. Extra details."
                }
            }
        }
        """;
        var utf8 = Encoding.UTF8.GetBytes(json);
        var node = JsonNode.Parse(json)!;

        // Set budget to 0 to prevent early exit (never achieved)
        var options = new SchemaBudgetOptions
        {
            MaxBudget = 0,
            Profile = SchemaBudgetProfile.Balanced
        };

        var pipeline = ProfilePipelines.Create(SchemaBudgetProfile.Balanced);
        var result = pipeline.Execute(node, utf8, options);

        // Balanced has: ParseStage, CanonicalizeStage, RemoveAnnotationsStage, TrimDescriptionsStage
        Assert.True(result.Report.Stages.Count >= 4);
    }

    [Fact]
    public void Execute_ReturnsCorrectSizes()
    {
        var json = """
        {
            "type": "string",
            "title": "Will be removed"
        }
        """;
        var utf8 = Encoding.UTF8.GetBytes(json);
        var node = JsonNode.Parse(json)!;

        var options = new SchemaBudgetOptions
        {
            MaxBudget = 1000,
            Profile = SchemaBudgetProfile.Safe
        };

        var pipeline = ProfilePipelines.Create(SchemaBudgetProfile.Safe);
        var result = pipeline.Execute(node, utf8, options);

        Assert.True(result.InputSize > 0);
        Assert.True(result.OutputSize > 0);
        Assert.True(result.OutputSize < result.InputSize); // Title was removed
    }

    private sealed class MockTokenEstimator : ITokenEstimator
    {
        private readonly int _returnValue;

        public MockTokenEstimator(int returnValue) => _returnValue = returnValue;

        public int EstimateTokens(ReadOnlySpan<byte> utf8Json) => _returnValue;
    }
}
