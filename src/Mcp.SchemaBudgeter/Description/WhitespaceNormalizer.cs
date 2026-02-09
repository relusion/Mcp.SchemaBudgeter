using System.Text;

namespace Mcp.SchemaBudgeter.Description;

/// <summary>
/// Normalizes whitespace in strings.
/// </summary>
internal static class WhitespaceNormalizer
{
    /// <summary>
    /// Normalizes whitespace in a string by:
    /// - Converting all whitespace sequences to single spaces
    /// - Trimming leading and trailing whitespace
    /// </summary>
    /// <param name="input">The input string.</param>
    /// <returns>The normalized string.</returns>
    public static string Normalize(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(input.Length);
        var previousWasWhitespace = false;
        var startIndex = 0;
        var endIndex = input.Length - 1;

        // Find first non-whitespace
        while (startIndex <= endIndex && char.IsWhiteSpace(input[startIndex]))
        {
            startIndex++;
        }

        // Find last non-whitespace
        while (endIndex >= startIndex && char.IsWhiteSpace(input[endIndex]))
        {
            endIndex--;
        }

        for (var i = startIndex; i <= endIndex; i++)
        {
            var c = input[i];

            if (char.IsWhiteSpace(c))
            {
                if (!previousWasWhitespace)
                {
                    sb.Append(' ');
                    previousWasWhitespace = true;
                }
            }
            else
            {
                sb.Append(c);
                previousWasWhitespace = false;
            }
        }

        return sb.ToString();
    }
}
