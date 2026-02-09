namespace Mcp.SchemaBudgeter.Internal;

/// <summary>
/// Simple token estimator that uses the heuristic of ceil(bytes/4).
/// </summary>
/// <remarks>
/// This is a rough approximation based on the observation that
/// most tokenizers produce about 1 token per 4 bytes of text on average.
/// For more accurate estimates, users should provide a custom <see cref="ITokenEstimator"/>.
/// </remarks>
internal sealed class SimpleTokenEstimator : ITokenEstimator
{
    /// <summary>
    /// Gets the singleton instance.
    /// </summary>
    public static SimpleTokenEstimator Instance { get; } = new();

    private SimpleTokenEstimator() { }

    /// <inheritdoc />
    public int EstimateTokens(ReadOnlySpan<byte> utf8Json)
    {
        return (int)Math.Ceiling(utf8Json.Length / 4.0);
    }
}
