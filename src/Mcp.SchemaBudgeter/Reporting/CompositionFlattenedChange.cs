namespace Mcp.SchemaBudgeter.Reporting;

/// <summary>
/// Records the flattening of a single-element composition (anyOf, oneOf, allOf).
/// </summary>
public sealed class CompositionFlattenedChange : SchemaChange
{
    /// <inheritdoc />
    public override string ChangeType => "CompositionFlattened";

    /// <summary>
    /// Gets the composition operator that was flattened (anyOf, oneOf, or allOf).
    /// </summary>
    public required string Operator { get; init; }
}
