namespace Mcp.SchemaBudgeter;

/// <summary>
/// Specifies how description values should be processed during budgeting.
/// </summary>
public enum DescriptionStrategy
{
    /// <summary>
    /// Use the profile's default strategy.
    /// </summary>
    Default,

    /// <summary>
    /// Keep descriptions unchanged.
    /// </summary>
    Keep,

    /// <summary>
    /// Extract the first sentence from each description.
    /// Falls back to word-boundary truncation if no sentence terminator is found.
    /// </summary>
    FirstSentence,

    /// <summary>
    /// Truncate descriptions at word boundaries to fit within the configured maximum characters.
    /// </summary>
    Truncate,

    /// <summary>
    /// Remove descriptions entirely.
    /// </summary>
    Remove
}
