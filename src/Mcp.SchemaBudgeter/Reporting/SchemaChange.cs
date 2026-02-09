namespace Mcp.SchemaBudgeter.Reporting;

/// <summary>
/// Base class for all schema change records.
/// </summary>
public abstract class SchemaChange
{
    /// <summary>
    /// Gets the JSON Pointer (RFC 6901) path to the location where the change was made.
    /// </summary>
    public required string JsonPointer { get; init; }

    /// <summary>
    /// Gets the type of change that was made.
    /// </summary>
    public abstract string ChangeType { get; }
}
