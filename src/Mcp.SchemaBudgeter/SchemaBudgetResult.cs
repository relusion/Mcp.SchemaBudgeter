using System.Text;
using Mcp.SchemaBudgeter.Reporting;

namespace Mcp.SchemaBudgeter;

/// <summary>
/// Contains the result of a schema budgeting operation.
/// </summary>
public sealed class SchemaBudgetResult
{
    private string? _outputJson;
    private readonly ReadOnlyMemory<byte> _outputUtf8Json;

    /// <summary>
    /// Gets the status of the budgeting operation.
    /// </summary>
    public BudgetStatus Status { get; }

    /// <summary>
    /// Gets the metric used for measuring the budget.
    /// </summary>
    public BudgetMetric Metric { get; }

    /// <summary>
    /// Gets the size of the input schema (in the configured metric).
    /// </summary>
    public int InputSize { get; }

    /// <summary>
    /// Gets the size of the output schema (in the configured metric).
    /// </summary>
    public int OutputSize { get; }

    /// <summary>
    /// Gets the primary output: UTF-8 encoded JSON bytes.
    /// Always populated on success.
    /// </summary>
    public ReadOnlyMemory<byte> OutputUtf8Json => _outputUtf8Json;

    /// <summary>
    /// Gets the UTF-16 string output. Lazily computed from <see cref="OutputUtf8Json"/> on first access.
    /// Avoid using if UTF-8 bytes are sufficient for your use case.
    /// </summary>
    public string OutputJson => _outputJson ??= Encoding.UTF8.GetString(_outputUtf8Json.Span);

    /// <summary>
    /// Gets the detailed report of changes made during budgeting.
    /// </summary>
    public SchemaBudgetReport Report { get; }

    /// <summary>
    /// Gets the SHA-256 fingerprint of the input schema structure, if fingerprinting was enabled in options.
    /// </summary>
    public string? FingerprintBefore { get; }

    /// <summary>
    /// Gets the SHA-256 fingerprint of the output schema structure, if fingerprinting was enabled in options.
    /// </summary>
    public string? FingerprintAfter { get; }

    /// <summary>
    /// Gets the error message if <see cref="Status"/> is <see cref="BudgetStatus.InvalidJson"/> or <see cref="BudgetStatus.Error"/>.
    /// </summary>
    public string? ErrorMessage { get; }

    /// <summary>
    /// Gets a value indicating whether the output fits within the configured budget.
    /// </summary>
    public bool FitsBudget => Status == BudgetStatus.Success;

    internal SchemaBudgetResult(
        BudgetStatus status,
        BudgetMetric metric,
        int inputSize,
        int outputSize,
        ReadOnlyMemory<byte> outputUtf8Json,
        SchemaBudgetReport report,
        string? fingerprintBefore = null,
        string? fingerprintAfter = null,
        string? errorMessage = null)
    {
        Status = status;
        Metric = metric;
        InputSize = inputSize;
        OutputSize = outputSize;
        _outputUtf8Json = outputUtf8Json;
        Report = report;
        FingerprintBefore = fingerprintBefore;
        FingerprintAfter = fingerprintAfter;
        ErrorMessage = errorMessage;
    }

    /// <summary>
    /// Creates an error result.
    /// </summary>
    internal static SchemaBudgetResult CreateError(
        BudgetStatus status,
        BudgetMetric metric,
        int inputSize,
        ReadOnlyMemory<byte> originalUtf8Json,
        string errorMessage,
        SchemaBudgetReport? report = null)
    {
        return new SchemaBudgetResult(
            status: status,
            metric: metric,
            inputSize: inputSize,
            outputSize: originalUtf8Json.Length,
            outputUtf8Json: originalUtf8Json,
            report: report ?? SchemaBudgetReport.Empty,
            errorMessage: errorMessage);
    }
}
