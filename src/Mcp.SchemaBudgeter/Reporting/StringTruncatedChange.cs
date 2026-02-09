namespace Mcp.SchemaBudgeter.Reporting;

/// <summary>
/// Records the truncation of a string value (typically a description).
/// </summary>
public sealed class StringTruncatedChange : SchemaChange
{
    /// <inheritdoc />
    public override string ChangeType => "StringTruncated";

    /// <summary>
    /// Gets the original length of the string before truncation.
    /// </summary>
    public required int OriginalLength { get; init; }

    /// <summary>
    /// Gets the new length of the string after truncation.
    /// </summary>
    public required int NewLength { get; init; }

    /// <summary>
    /// Gets the strategy that was used for truncation.
    /// </summary>
    public required DescriptionStrategy Strategy { get; init; }
}
