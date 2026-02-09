using System.Text;
using System.Text.Json.Nodes;
using Mcp.SchemaBudgeter.Internal;
using Mcp.SchemaBudgeter.Pipeline;
using Mcp.SchemaBudgeter.Reporting;

namespace Mcp.SchemaBudgeter;

/// <summary>
/// Provides methods for budgeting JSON Schema documents to fit within configurable size limits.
/// </summary>
/// <remarks>
/// This class is thread-safe. All methods are stateless and can be called concurrently.
/// </remarks>
public static class SchemaBudgeter
{
    /// <summary>
    /// Budgets the given JSON Schema string to fit within the configured budget.
    /// </summary>
    /// <param name="schema">The JSON Schema as a UTF-16 string.</param>
    /// <param name="options">The budgeting options, or null to use defaults.</param>
    /// <returns>A result containing the budgeted schema and metadata.</returns>
    public static SchemaBudgetResult Budget(string schema, SchemaBudgetOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(schema);

        var utf8Bytes = Encoding.UTF8.GetBytes(schema);
        return Budget(utf8Bytes, options);
    }

    /// <summary>
    /// Budgets the given JSON Schema bytes to fit within the configured budget.
    /// </summary>
    /// <param name="schemaUtf8">The JSON Schema as UTF-8 encoded bytes.</param>
    /// <param name="options">The budgeting options, or null to use defaults.</param>
    /// <returns>A result containing the budgeted schema and metadata.</returns>
    public static SchemaBudgetResult Budget(ReadOnlyMemory<byte> schemaUtf8, SchemaBudgetOptions? options = null)
    {
        options ??= SchemaBudgetOptions.Default;

        // Check input size limit
        if (schemaUtf8.Length > options.MaxInputUtf8Bytes)
        {
            return SchemaBudgetResult.CreateError(
                status: BudgetStatus.Error,
                metric: options.Metric,
                inputSize: schemaUtf8.Length,
                originalUtf8Json: schemaUtf8,
                errorMessage: $"Input exceeds maximum allowed size of {options.MaxInputUtf8Bytes} bytes.");
        }

        // Parse the JSON
        JsonNode? schema;
        try
        {
            schema = JsonNode.Parse(schemaUtf8.Span);
        }
        catch (Exception ex)
        {
            return SchemaBudgetResult.CreateError(
                status: BudgetStatus.InvalidJson,
                metric: options.Metric,
                inputSize: schemaUtf8.Length,
                originalUtf8Json: schemaUtf8,
                errorMessage: $"Failed to parse JSON: {ex.Message}");
        }

        if (schema is null)
        {
            return SchemaBudgetResult.CreateError(
                status: BudgetStatus.InvalidJson,
                metric: options.Metric,
                inputSize: schemaUtf8.Length,
                originalUtf8Json: schemaUtf8,
                errorMessage: "Schema parsed to null.");
        }

        return BudgetCore(schema, schemaUtf8, options);
    }

    /// <summary>
    /// Budgets the given JSON Schema node to fit within the configured budget.
    /// </summary>
    /// <param name="schema">The JSON Schema as a JsonNode.</param>
    /// <param name="options">The budgeting options, or null to use defaults.</param>
    /// <returns>A result containing the budgeted schema and metadata.</returns>
    public static SchemaBudgetResult Budget(JsonNode schema, SchemaBudgetOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(schema);

        options ??= SchemaBudgetOptions.Default;

        // Serialize to UTF-8 for consistent size measurement
        var writer = new Serialization.CanonicalJsonWriter();
        var utf8Bytes = writer.Write(schema);

        // Check input size limit
        if (utf8Bytes.Length > options.MaxInputUtf8Bytes)
        {
            return SchemaBudgetResult.CreateError(
                status: BudgetStatus.Error,
                metric: options.Metric,
                inputSize: utf8Bytes.Length,
                originalUtf8Json: utf8Bytes,
                errorMessage: $"Input exceeds maximum allowed size of {options.MaxInputUtf8Bytes} bytes.");
        }

        return BudgetCore(schema, utf8Bytes, options);
    }

    private static SchemaBudgetResult BudgetCore(
        JsonNode schema,
        ReadOnlyMemory<byte> inputUtf8,
        SchemaBudgetOptions options)
    {
        var inputSize = BudgetPipeline.MeasureSize(inputUtf8, options);

        // Compute input fingerprint if requested
        string? fingerprintBefore = null;
        if (options.IncludeFingerprints)
        {
            fingerprintBefore = Fingerprint.SchemaFingerprinter.Compute(schema, options.Fingerprint);
        }

        // Create and execute the pipeline
        var pipeline = ProfilePipelines.Create(options.Profile);
        PipelineResult pipelineResult;

        try
        {
            pipelineResult = pipeline.Execute(schema, inputUtf8, options);
        }
        catch (Exception ex)
        {
            // Handle CustomKeyFilter exceptions
            if (ex.InnerException is not null || ex.Message.Contains("CustomKeyFilter", StringComparison.OrdinalIgnoreCase))
            {
                return SchemaBudgetResult.CreateError(
                    status: BudgetStatus.Error,
                    metric: options.Metric,
                    inputSize: inputSize,
                    originalUtf8Json: inputUtf8,
                    errorMessage: $"Error during budgeting: {ex.Message}");
            }
            throw;
        }

        // Compute output fingerprint if requested
        string? fingerprintAfter = null;
        if (options.IncludeFingerprints)
        {
            fingerprintAfter = Fingerprint.SchemaFingerprinter.Compute(pipelineResult.OutputSchema, options.Fingerprint);
        }

        var outputSize = pipelineResult.OutputSize;
        var fitsBudget = outputSize <= options.MaxBudget;

        // Handle violation mode
        if (!fitsBudget)
        {
            switch (options.ViolationMode)
            {
                case BudgetViolationMode.Throw:
                    throw new SchemaBudgetException(
                        status: BudgetStatus.OverBudget,
                        report: pipelineResult.Report,
                        achievedSize: outputSize,
                        targetBudget: options.MaxBudget,
                        message: $"Schema could not be budgeted to fit within {options.MaxBudget} {options.Metric}. Best effort size: {outputSize}");

                case BudgetViolationMode.ReturnOriginal:
                    return new SchemaBudgetResult(
                        status: BudgetStatus.OverBudget,
                        metric: options.Metric,
                        inputSize: inputSize,
                        outputSize: inputSize,
                        outputUtf8Json: inputUtf8,
                        report: pipelineResult.Report,
                        fingerprintBefore: fingerprintBefore,
                        fingerprintAfter: fingerprintBefore); // Same as before since returning original

                case BudgetViolationMode.ReturnBestEffort:
                default:
                    return new SchemaBudgetResult(
                        status: BudgetStatus.OverBudget,
                        metric: options.Metric,
                        inputSize: inputSize,
                        outputSize: outputSize,
                        outputUtf8Json: pipelineResult.OutputUtf8,
                        report: pipelineResult.Report,
                        fingerprintBefore: fingerprintBefore,
                        fingerprintAfter: fingerprintAfter);
            }
        }

        return new SchemaBudgetResult(
            status: BudgetStatus.Success,
            metric: options.Metric,
            inputSize: inputSize,
            outputSize: outputSize,
            outputUtf8Json: pipelineResult.OutputUtf8,
            report: pipelineResult.Report,
            fingerprintBefore: fingerprintBefore,
            fingerprintAfter: fingerprintAfter);
    }
}
