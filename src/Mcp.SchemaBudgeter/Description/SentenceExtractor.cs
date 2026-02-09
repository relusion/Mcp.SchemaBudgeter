using System.Text.RegularExpressions;

namespace Mcp.SchemaBudgeter.Description;

/// <summary>
/// Extracts the first sentence from a text string.
/// </summary>
internal static partial class SentenceExtractor
{
    // Compiled regex for sentence detection: . ? ! followed by whitespace or end
    [GeneratedRegex(@"[.!?](?=\s|$)", RegexOptions.CultureInvariant)]
    private static partial Regex SentenceEndRegex();

    /// <summary>
    /// Extracts the first sentence from the input text.
    /// </summary>
    /// <param name="input">The input text (should be whitespace-normalized).</param>
    /// <param name="maxChars">Maximum characters to return if no sentence terminator found.</param>
    /// <returns>The first sentence, or truncated text if no sentence terminator found.</returns>
    public static string ExtractFirst(string input, int maxChars)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        var match = SentenceEndRegex().Match(input);

        if (match.Success)
        {
            // Include the sentence terminator
            var endIndex = match.Index + 1;
            var sentence = input[..endIndex];

            // If the sentence fits within maxChars, return it
            if (sentence.Length <= maxChars)
            {
                return sentence;
            }

            // Sentence is too long, fall back to truncation
            return WordBoundaryTruncator.Truncate(input, maxChars);
        }

        // No sentence terminator found, truncate at word boundary
        return WordBoundaryTruncator.Truncate(input, maxChars);
    }
}
