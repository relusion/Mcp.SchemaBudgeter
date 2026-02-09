namespace Mcp.SchemaBudgeter;

/// <summary>
/// Options for controlling how descriptions are processed during budgeting.
/// </summary>
public sealed class DescriptionBudgetOptions
{
    /// <summary>
    /// Gets or sets the strategy for processing descriptions.
    /// </summary>
    public DescriptionStrategy Strategy { get; init; } = DescriptionStrategy.Default;

    /// <summary>
    /// Gets or sets the maximum characters to keep when truncating descriptions.
    /// </summary>
    public int MaxChars { get; init; } = 200;

    /// <summary>
    /// Gets or sets the maximum depth at which to keep descriptions.
    /// Descriptions deeper than this will be removed (in Balanced/Aggressive profiles).
    /// </summary>
    public int MaxDepthToKeep { get; init; } = 3;

    /// <summary>
    /// Gets or sets a value indicating whether to keep property-level descriptions.
    /// </summary>
    public bool KeepPropertyDescriptions { get; init; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to keep the root schema's description.
    /// </summary>
    public bool KeepRootDescription { get; init; } = true;
}
