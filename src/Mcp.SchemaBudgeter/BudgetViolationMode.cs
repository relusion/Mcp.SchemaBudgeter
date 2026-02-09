namespace Mcp.SchemaBudgeter;

/// <summary>
/// Specifies how to handle situations where the budget cannot be achieved.
/// </summary>
public enum BudgetViolationMode
{
    /// <summary>
    /// Return the smallest achievable output with <see cref="BudgetStatus.OverBudget"/> status.
    /// This is the default behavior.
    /// </summary>
    ReturnBestEffort,

    /// <summary>
    /// Throw a <see cref="SchemaBudgetException"/> when the budget cannot be achieved.
    /// </summary>
    Throw,

    /// <summary>
    /// Return the original schema with <see cref="BudgetStatus.OverBudget"/> status.
    /// </summary>
    ReturnOriginal
}
