using System.Text;

namespace Mcp.SchemaBudgeter.Mcp;

/// <summary>
/// Contains the result of budgeting an MCP tool array.
/// </summary>
public sealed class McpToolsBudgetResult
{
    private string? _outputJson;
    private readonly ReadOnlyMemory<byte> _outputUtf8Json;

    /// <summary>
    /// Gets a value indicating whether all tools were successfully budgeted.
    /// </summary>
    public bool Success => ToolResults.All(r => r.Result.Status == BudgetStatus.Success);

    /// <summary>
    /// Gets the primary output: UTF-8 encoded JSON bytes of the budgeted tool array.
    /// </summary>
    public ReadOnlyMemory<byte> OutputUtf8Json => _outputUtf8Json;

    /// <summary>
    /// Gets the UTF-16 string output. Lazily computed from <see cref="OutputUtf8Json"/> on first access.
    /// </summary>
    public string OutputJson => _outputJson ??= Encoding.UTF8.GetString(_outputUtf8Json.Span);

    /// <summary>
    /// Gets the results for each tool in the array.
    /// </summary>
    public IReadOnlyList<McpToolBudgetResult> ToolResults { get; }

    /// <summary>
    /// Gets the total input size across all tools.
    /// </summary>
    public int TotalInputSize { get; }

    /// <summary>
    /// Gets the total output size across all tools.
    /// </summary>
    public int TotalOutputSize { get; }

    internal McpToolsBudgetResult(
        ReadOnlyMemory<byte> outputUtf8Json,
        IReadOnlyList<McpToolBudgetResult> toolResults,
        int totalInputSize,
        int totalOutputSize)
    {
        _outputUtf8Json = outputUtf8Json;
        ToolResults = toolResults;
        TotalInputSize = totalInputSize;
        TotalOutputSize = totalOutputSize;
    }
}

/// <summary>
/// Contains the budget result for a single MCP tool.
/// </summary>
public sealed class McpToolBudgetResult
{
    /// <summary>
    /// Gets the tool name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the budget result for this tool's schema.
    /// </summary>
    public SchemaBudgetResult Result { get; }

    internal McpToolBudgetResult(string name, SchemaBudgetResult result)
    {
        Name = name;
        Result = result;
    }
}
