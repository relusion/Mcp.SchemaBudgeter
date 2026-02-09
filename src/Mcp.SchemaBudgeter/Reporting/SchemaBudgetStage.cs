namespace Mcp.SchemaBudgeter.Reporting;

/// <summary>
/// Contains metrics for a single pipeline stage execution.
/// </summary>
public sealed class SchemaBudgetStage
{
    /// <summary>
    /// Gets the name of the stage.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the size of the schema before this stage was applied (in the configured metric).
    /// </summary>
    public required int InputSize { get; init; }

    /// <summary>
    /// Gets the size of the schema after this stage was applied (in the configured metric).
    /// </summary>
    public required int OutputSize { get; init; }

    /// <summary>
    /// Gets a value indicating whether this stage made changes to the schema.
    /// </summary>
    public required bool Applied { get; init; }
}
