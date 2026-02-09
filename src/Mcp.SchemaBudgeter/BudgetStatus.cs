namespace Mcp.SchemaBudgeter;

/// <summary>
/// Indicates the outcome of a schema budgeting operation.
/// </summary>
public enum BudgetStatus
{
    /// <summary>
    /// The schema was successfully budgeted and fits within the configured budget.
    /// </summary>
    Success,

    /// <summary>
    /// The schema exceeds the budget even after applying all available compaction stages.
    /// </summary>
    OverBudget,

    /// <summary>
    /// The input was not valid JSON and could not be parsed.
    /// </summary>
    InvalidJson,

    /// <summary>
    /// An error occurred during processing (e.g., input too large, custom filter exception).
    /// </summary>
    Error
}
