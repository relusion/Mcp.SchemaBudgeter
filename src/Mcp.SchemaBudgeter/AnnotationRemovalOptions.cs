namespace Mcp.SchemaBudgeter;

/// <summary>
/// Options for controlling which annotation keywords are removed during budgeting.
/// </summary>
public sealed class AnnotationRemovalOptions
{
    /// <summary>
    /// Gets or sets a value indicating whether to remove the "title" keyword.
    /// </summary>
    public bool RemoveTitle { get; init; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to remove the "examples" keyword.
    /// </summary>
    public bool RemoveExamples { get; init; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to remove the "default" keyword.
    /// This is preserved by default as it can be useful for LLMs.
    /// </summary>
    public bool RemoveDefault { get; init; } = false;

    /// <summary>
    /// Gets or sets a value indicating whether to remove the "deprecated" keyword.
    /// </summary>
    public bool RemoveDeprecated { get; init; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to remove "readOnly" and "writeOnly" keywords.
    /// </summary>
    public bool RemoveReadWriteOnly { get; init; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to remove "$comment" and "comment" keywords.
    /// </summary>
    public bool RemoveComments { get; init; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to remove custom metadata keys (x-* and x_* prefixes).
    /// </summary>
    public bool RemoveCustomXKeys { get; init; } = true;

    /// <summary>
    /// Gets or sets a custom filter function to determine if a key should be removed.
    /// Return true to remove the key, false to keep it.
    /// </summary>
    /// <remarks>
    /// If this function throws an exception, the budgeting operation will return
    /// <see cref="BudgetStatus.Error"/>.
    /// </remarks>
    public Func<string, bool>? CustomKeyFilter { get; init; }

    /// <summary>
    /// Gets or sets a set of keys that should always be preserved, regardless of other settings.
    /// </summary>
    public HashSet<string> PreserveKeys { get; init; } = new(StringComparer.Ordinal);
}
