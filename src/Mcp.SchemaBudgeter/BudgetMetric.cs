namespace Mcp.SchemaBudgeter;

/// <summary>
/// Specifies how the schema size is measured for budget enforcement.
/// </summary>
public enum BudgetMetric
{
    /// <summary>
    /// Measure size as UTF-8 byte length. This is the default and most accurate for JSON payloads.
    /// </summary>
    Utf8Bytes,

    /// <summary>
    /// Measure size as UTF-16 code unit count (string length).
    /// </summary>
    Chars,

    /// <summary>
    /// Estimate token count using a simple heuristic (ceil(utf8Bytes / 4.0)).
    /// Use <see cref="ITokenEstimator"/> for more accurate estimation.
    /// </summary>
    EstimatedTokens
}
