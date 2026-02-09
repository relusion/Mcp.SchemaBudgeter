namespace Mcp.SchemaBudgeter;

/// <summary>
/// Interface for custom token estimation implementations.
/// </summary>
/// <remarks>
/// Implementers are responsible for ensuring thread safety if the estimator
/// will be used concurrently.
/// </remarks>
public interface ITokenEstimator
{
    /// <summary>
    /// Estimates the number of tokens for the given UTF-8 JSON bytes.
    /// </summary>
    /// <param name="utf8Json">The UTF-8 encoded JSON bytes.</param>
    /// <returns>The estimated token count.</returns>
    int EstimateTokens(ReadOnlySpan<byte> utf8Json);
}
