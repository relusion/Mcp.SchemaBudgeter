namespace Mcp.SchemaBudgeter.Mcp;

/// <summary>
/// Options for budgeting MCP tool arrays.
/// </summary>
public sealed class McpToolsBudgetOptions
{
    /// <summary>
    /// Gets or sets the default options to use for all tools.
    /// </summary>
    public SchemaBudgetOptions DefaultOptions { get; init; } = SchemaBudgetOptions.Default;

    /// <summary>
    /// Gets or sets per-tool budget overrides.
    /// Key is the tool name, value is the maximum budget for that tool.
    /// </summary>
    public Dictionary<string, int> PerToolBudgets { get; init; } = new(StringComparer.Ordinal);

    /// <summary>
    /// Gets or sets a value indicating whether to continue processing remaining tools
    /// if one tool fails to budget.
    /// </summary>
    public bool ContinueOnError { get; init; } = true;
}
