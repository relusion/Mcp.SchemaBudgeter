namespace Mcp.SchemaBudgeter;

/// <summary>
/// Predefined compaction profiles that control the trade-off between schema fidelity and size reduction.
/// </summary>
public enum SchemaBudgetProfile
{
    /// <summary>
    /// Safe profile: Only removes annotation keywords (title, $comment, examples, x-* keys).
    /// Descriptions are preserved. Validation semantics are fully maintained.
    /// </summary>
    Safe,

    /// <summary>
    /// Balanced profile: Removes annotations and truncates descriptions to first sentence.
    /// Single-element compositions may be flattened. Good default for most use cases.
    /// </summary>
    Balanced,

    /// <summary>
    /// Aggressive profile: Maximum compaction. Deep descriptions are removed entirely.
    /// Use when size constraints are critical and some loss of documentation is acceptable.
    /// </summary>
    Aggressive
}
