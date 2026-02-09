namespace Mcp.SchemaBudgeter.Reporting;

/// <summary>
/// Contains detailed information about the changes made during schema budgeting.
/// </summary>
public sealed class SchemaBudgetReport
{
    /// <summary>
    /// Gets an empty report with no stages, changes, or warnings.
    /// </summary>
    public static SchemaBudgetReport Empty { get; } = new(
        Array.Empty<SchemaBudgetStage>(),
        Array.Empty<SchemaChange>(),
        Array.Empty<string>());

    /// <summary>
    /// Gets the list of stages that were executed during budgeting.
    /// </summary>
    public IReadOnlyList<SchemaBudgetStage> Stages { get; }

    /// <summary>
    /// Gets the list of changes made to the schema.
    /// </summary>
    public IReadOnlyList<SchemaChange> Changes { get; }

    /// <summary>
    /// Gets any warnings generated during processing.
    /// </summary>
    public IReadOnlyList<string> Warnings { get; }

    /// <summary>
    /// Gets the name of the stage where early exit occurred, if applicable.
    /// </summary>
    public string? EarlyExitStage { get; init; }

    internal SchemaBudgetReport(
        IReadOnlyList<SchemaBudgetStage> stages,
        IReadOnlyList<SchemaChange> changes,
        IReadOnlyList<string> warnings)
    {
        Stages = stages;
        Changes = changes;
        Warnings = warnings;
    }
}
