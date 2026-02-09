using System.Text;

namespace Mcp.SchemaBudgeter.Internal;

/// <summary>
/// Builds RFC 6901 compliant JSON Pointer paths.
/// </summary>
/// <remarks>
/// JSON Pointer uses "/" as a path separator.
/// Special characters are escaped: "~" becomes "~0", "/" becomes "~1".
/// </remarks>
internal sealed class JsonPointerBuilder
{
    private readonly StringBuilder _builder;

    /// <summary>
    /// Initializes a new instance starting from the root.
    /// </summary>
    public JsonPointerBuilder()
    {
        _builder = new StringBuilder();
    }

    /// <summary>
    /// Initializes a new instance with an existing path.
    /// </summary>
    private JsonPointerBuilder(string existingPath)
    {
        _builder = new StringBuilder(existingPath);
    }

    /// <summary>
    /// Gets the current JSON Pointer path.
    /// </summary>
    public string Path => _builder.ToString();

    /// <summary>
    /// Gets the length of the current path.
    /// </summary>
    public int Length => _builder.Length;

    /// <summary>
    /// Creates a new builder with the specified property appended.
    /// </summary>
    /// <param name="propertyName">The property name to append.</param>
    /// <returns>A new builder with the property appended.</returns>
    public JsonPointerBuilder Append(string propertyName)
    {
        var newBuilder = new JsonPointerBuilder(_builder.ToString());
        newBuilder._builder.Append('/');
        newBuilder.AppendEscaped(propertyName);
        return newBuilder;
    }

    /// <summary>
    /// Creates a new builder with the specified array index appended.
    /// </summary>
    /// <param name="index">The array index to append.</param>
    /// <returns>A new builder with the index appended.</returns>
    public JsonPointerBuilder Append(int index)
    {
        var newBuilder = new JsonPointerBuilder(_builder.ToString());
        newBuilder._builder.Append('/');
        newBuilder._builder.Append(index);
        return newBuilder;
    }

    /// <summary>
    /// Appends an escaped property name to the internal builder.
    /// </summary>
    private void AppendEscaped(string propertyName)
    {
        foreach (var c in propertyName)
        {
            switch (c)
            {
                case '~':
                    _builder.Append("~0");
                    break;
                case '/':
                    _builder.Append("~1");
                    break;
                default:
                    _builder.Append(c);
                    break;
            }
        }
    }

    /// <summary>
    /// Creates a JSON Pointer from a sequence of path segments.
    /// </summary>
    /// <param name="segments">The path segments.</param>
    /// <returns>The JSON Pointer string.</returns>
    public static string FromSegments(params string[] segments)
    {
        if (segments.Length == 0)
        {
            return "";
        }

        var builder = new JsonPointerBuilder();
        foreach (var segment in segments)
        {
            builder = builder.Append(segment);
        }
        return builder.Path;
    }

    /// <summary>
    /// Escapes a single segment for use in a JSON Pointer.
    /// </summary>
    /// <param name="segment">The segment to escape.</param>
    /// <returns>The escaped segment.</returns>
    public static string EscapeSegment(string segment)
    {
        if (!segment.Contains('~') && !segment.Contains('/'))
        {
            return segment;
        }

        var sb = new StringBuilder(segment.Length + 4);
        foreach (var c in segment)
        {
            switch (c)
            {
                case '~':
                    sb.Append("~0");
                    break;
                case '/':
                    sb.Append("~1");
                    break;
                default:
                    sb.Append(c);
                    break;
            }
        }
        return sb.ToString();
    }

    /// <summary>
    /// Unescapes a JSON Pointer segment.
    /// </summary>
    /// <param name="escapedSegment">The escaped segment.</param>
    /// <returns>The unescaped segment.</returns>
    public static string UnescapeSegment(string escapedSegment)
    {
        if (!escapedSegment.Contains('~'))
        {
            return escapedSegment;
        }

        var sb = new StringBuilder(escapedSegment.Length);
        var i = 0;
        while (i < escapedSegment.Length)
        {
            if (escapedSegment[i] == '~' && i + 1 < escapedSegment.Length)
            {
                switch (escapedSegment[i + 1])
                {
                    case '0':
                        sb.Append('~');
                        i += 2;
                        continue;
                    case '1':
                        sb.Append('/');
                        i += 2;
                        continue;
                }
            }
            sb.Append(escapedSegment[i]);
            i++;
        }
        return sb.ToString();
    }

    /// <inheritdoc />
    public override string ToString() => Path;
}
