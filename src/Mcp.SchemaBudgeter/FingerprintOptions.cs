namespace Mcp.SchemaBudgeter;

/// <summary>
/// Options for controlling fingerprint computation.
/// </summary>
public sealed class FingerprintOptions
{
    /// <summary>
    /// Gets or sets a value indicating whether to ignore annotation keywords when computing fingerprints.
    /// </summary>
    public bool IgnoreAnnotations { get; init; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to include the "required" array in fingerprints.
    /// </summary>
    public bool IncludeRequiredSet { get; init; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to include property names in fingerprints.
    /// </summary>
    public bool IncludePropertyNames { get; init; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to include type declarations in fingerprints.
    /// </summary>
    public bool IncludeTypes { get; init; } = true;
}
