namespace Mcp.SchemaBudgeter.Reporting;

/// <summary>
/// Records the removal of a key from a JSON object.
/// </summary>
public sealed class KeyRemovedChange : SchemaChange
{
    /// <inheritdoc />
    public override string ChangeType => "KeyRemoved";

    /// <summary>
    /// Gets the name of the key that was removed.
    /// </summary>
    public required string Key { get; init; }
}
