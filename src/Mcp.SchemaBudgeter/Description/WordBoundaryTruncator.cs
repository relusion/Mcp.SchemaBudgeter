using System.Text;

namespace Mcp.SchemaBudgeter.Description;

/// <summary>
/// Truncates strings at word boundaries, preserving UTF-8 integrity.
/// </summary>
internal static class WordBoundaryTruncator
{
    /// <summary>
    /// Truncates a string at a word boundary, ensuring the result doesn't exceed maxChars.
    /// </summary>
    /// <param name="input">The input string to truncate.</param>
    /// <param name="maxChars">Maximum number of characters in the result.</param>
    /// <param name="ellipsis">Optional ellipsis to append (e.g., "...").</param>
    /// <returns>The truncated string.</returns>
    public static string Truncate(string input, int maxChars, string? ellipsis = null)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        if (input.Length <= maxChars)
        {
            return input;
        }

        var ellipsisLength = ellipsis?.Length ?? 0;
        var targetLength = maxChars - ellipsisLength;

        if (targetLength <= 0)
        {
            return ellipsis ?? string.Empty;
        }

        // Find the last word boundary before or at targetLength
        var cutIndex = FindWordBoundary(input, targetLength);

        if (cutIndex <= 0)
        {
            // No word boundary found, fall back to character-based truncation
            // But ensure we don't split a surrogate pair
            cutIndex = FindSafeCharacterBoundary(input, targetLength);
        }

        var result = input[..cutIndex].TrimEnd();

        if (ellipsis is not null)
        {
            return result + ellipsis;
        }

        return result;
    }

    /// <summary>
    /// Finds the last word boundary (space) at or before the given index.
    /// </summary>
    private static int FindWordBoundary(string input, int maxIndex)
    {
        // Start from maxIndex and search backwards for a space
        for (var i = Math.Min(maxIndex, input.Length - 1); i >= 0; i--)
        {
            if (char.IsWhiteSpace(input[i]))
            {
                return i;
            }
        }

        // No word boundary found
        return -1;
    }

    /// <summary>
    /// Finds a safe character boundary that doesn't split a UTF-16 surrogate pair.
    /// </summary>
    private static int FindSafeCharacterBoundary(string input, int targetIndex)
    {
        if (targetIndex >= input.Length)
        {
            return input.Length;
        }

        // Check if we're at a high surrogate - if so, don't split the pair
        if (char.IsHighSurrogate(input[targetIndex]) && targetIndex > 0)
        {
            return targetIndex;
        }

        // Check if the character before targetIndex is a high surrogate
        // If so, we need to include the low surrogate too
        if (targetIndex > 0 && char.IsHighSurrogate(input[targetIndex - 1]))
        {
            // targetIndex-1 is high surrogate, so we need to include both
            if (targetIndex < input.Length && char.IsLowSurrogate(input[targetIndex]))
            {
                return targetIndex + 1;
            }
        }

        return targetIndex;
    }
}
