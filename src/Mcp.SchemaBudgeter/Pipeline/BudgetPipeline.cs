using System.Text.Json.Nodes;
using Mcp.SchemaBudgeter.Internal;
using Mcp.SchemaBudgeter.Reporting;

namespace Mcp.SchemaBudgeter.Pipeline;

/// <summary>
/// Orchestrates the execution of budget pipeline stages.
/// </summary>
internal sealed class BudgetPipeline
{
    private readonly IReadOnlyList<IBudgetStage> _stages;

    /// <summary>
    /// Initializes a new instance of the <see cref="BudgetPipeline"/> class.
    /// </summary>
    public BudgetPipeline(IEnumerable<IBudgetStage> stages)
    {
        _stages = stages.ToList().AsReadOnly();
    }

    /// <summary>
    /// Executes the pipeline on the given input.
    /// </summary>
    public PipelineResult Execute(
        JsonNode inputSchema,
        ReadOnlyMemory<byte> inputUtf8,
        SchemaBudgetOptions options)
    {
        var report = new ChangeReportBuilder();
        var context = new StageContext(
            schema: inputSchema,
            schemaUtf8: inputUtf8,
            options: options,
            originalInputUtf8: inputUtf8,
            report: report);

        var inputSize = MeasureSize(inputUtf8, options);
        var lastOutputSize = inputSize;

        foreach (var stage in _stages)
        {
            var stageInputSize = lastOutputSize;
            var result = stage.Execute(context);

            lastOutputSize = MeasureSize(result.OutputUtf8, options);
            report.AddStage(stage.Name, stageInputSize, lastOutputSize, result.Applied);

            context = context.WithSchema(result.Schema, result.OutputUtf8);

            // Early exit if budget achieved (for non-mandatory stages)
            if (!stage.AlwaysRun && lastOutputSize <= options.MaxBudget)
            {
                report.MarkEarlyExit(stage.Name);
                break;
            }
        }

        return new PipelineResult
        {
            OutputSchema = context.Schema,
            OutputUtf8 = context.SchemaUtf8,
            InputSize = inputSize,
            OutputSize = lastOutputSize,
            Report = report.Build()
        };
    }

    /// <summary>
    /// Measures the size of the given UTF-8 bytes according to the configured metric.
    /// </summary>
    internal static int MeasureSize(ReadOnlyMemory<byte> utf8Bytes, SchemaBudgetOptions options)
    {
        return options.Metric switch
        {
            BudgetMetric.Utf8Bytes => utf8Bytes.Length,
            BudgetMetric.Chars => System.Text.Encoding.UTF8.GetCharCount(utf8Bytes.Span),
            BudgetMetric.EstimatedTokens => options.TokenEstimator is not null
                ? options.TokenEstimator.EstimateTokens(utf8Bytes.Span)
                : (int)Math.Ceiling(utf8Bytes.Length / 4.0),
            _ => utf8Bytes.Length
        };
    }
}

/// <summary>
/// Contains the result of pipeline execution.
/// </summary>
internal sealed class PipelineResult
{
    public required JsonNode OutputSchema { get; init; }
    public required ReadOnlyMemory<byte> OutputUtf8 { get; init; }
    public required int InputSize { get; init; }
    public required int OutputSize { get; init; }
    public required SchemaBudgetReport Report { get; init; }
}
