namespace Mcp.SchemaBudgeter;

/// <summary>
/// Options for controlling structural simplifications during budgeting.
/// </summary>
public sealed class StructuralSimplificationOptions
{
    /// <summary>
    /// Gets or sets a value indicating whether to flatten single-element compositions
    /// (anyOf, oneOf, allOf with exactly one element where the wrapper has no other meaningful keys).
    /// </summary>
    public bool FlattenSingleElementCompositions { get; init; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to remove empty composition arrays
    /// (anyOf, oneOf, allOf with zero elements).
    /// </summary>
    public bool RemoveEmptyAllOfAnyOfOneOf { get; init; } = true;
}
