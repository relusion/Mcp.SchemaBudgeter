namespace Mcp.SchemaBudgeter;

/// <summary>
/// Options for configuring a schema budgeting operation.
/// </summary>
public sealed class SchemaBudgetOptions
{
    /// <summary>
    /// Gets the default options instance.
    /// </summary>
    public static SchemaBudgetOptions Default { get; } = new();

    /// <summary>
    /// Gets or sets the metric used for measuring the budget.
    /// </summary>
    public BudgetMetric Metric { get; init; } = BudgetMetric.Utf8Bytes;

    /// <summary>
    /// Gets or sets the maximum budget (in the configured metric).
    /// </summary>
    public int MaxBudget { get; init; } = 8000;

    /// <summary>
    /// Gets or sets how to handle situations where the budget cannot be achieved.
    /// </summary>
    public BudgetViolationMode ViolationMode { get; init; } = BudgetViolationMode.ReturnBestEffort;

    /// <summary>
    /// Gets or sets the compaction profile to use.
    /// </summary>
    public SchemaBudgetProfile Profile { get; init; } = SchemaBudgetProfile.Balanced;

    /// <summary>
    /// Gets or sets a value indicating whether to sort object keys lexicographically.
    /// This is required for deterministic output.
    /// </summary>
    public bool CanonicalizeKeyOrder { get; init; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to remove unnecessary whitespace from the output.
    /// </summary>
    public bool MinifyJson { get; init; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to preserve validation semantics.
    /// When true, structural keywords are never removed.
    /// </summary>
    public bool PreserveValidationSemantics { get; init; } = true;

    /// <summary>
    /// Gets or sets the maximum input size in UTF-8 bytes.
    /// Inputs larger than this will return <see cref="BudgetStatus.Error"/>.
    /// </summary>
    public int MaxInputUtf8Bytes { get; init; } = 1024 * 1024; // 1MB

    /// <summary>
    /// Gets or sets a value indicating whether to compute fingerprints before and after budgeting.
    /// </summary>
    public bool IncludeFingerprints { get; init; } = false;

    /// <summary>
    /// Gets or sets the options for description processing.
    /// </summary>
    public DescriptionBudgetOptions Description { get; init; } = new();

    /// <summary>
    /// Gets or sets the options for annotation removal.
    /// </summary>
    public AnnotationRemovalOptions Annotations { get; init; } = new();

    /// <summary>
    /// Gets or sets the options for structural simplification.
    /// </summary>
    public StructuralSimplificationOptions Structural { get; init; } = new();

    /// <summary>
    /// Gets or sets the options for fingerprint computation.
    /// </summary>
    public FingerprintOptions Fingerprint { get; init; } = new();

    /// <summary>
    /// Gets or sets a custom token estimator to use instead of the built-in heuristic.
    /// </summary>
    public ITokenEstimator? TokenEstimator { get; init; }
}
