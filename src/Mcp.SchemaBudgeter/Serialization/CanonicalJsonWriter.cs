using System.Buffers;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Mcp.SchemaBudgeter.Serialization;

/// <summary>
/// Produces deterministic, canonical UTF-8 JSON output with lexicographically sorted keys.
/// </summary>
/// <remarks>
/// <para>
/// This writer guarantees deterministic output by:
/// - Sorting object keys lexicographically using <see cref="StringComparer.Ordinal"/>
/// - Producing minified JSON with no unnecessary whitespace
/// - Using consistent formatting for all value types
/// </para>
/// <para>
/// This class is NOT thread-safe. Create a new instance per operation or use thread-local storage.
/// </para>
/// </remarks>
internal sealed class CanonicalJsonWriter
{
    private readonly ArrayBufferWriter<byte> _buffer;

    /// <summary>
    /// Initializes a new instance of the <see cref="CanonicalJsonWriter"/> class.
    /// </summary>
    /// <param name="initialCapacity">Initial buffer capacity in bytes.</param>
    public CanonicalJsonWriter(int initialCapacity = 256)
    {
        _buffer = new ArrayBufferWriter<byte>(initialCapacity);
    }

    /// <summary>
    /// Writes a JsonNode to canonical UTF-8 JSON format.
    /// </summary>
    /// <param name="node">The JsonNode to serialize.</param>
    /// <returns>A copy of the serialized UTF-8 bytes.</returns>
    public byte[] Write(JsonNode? node)
    {
        _buffer.Clear();

        using var writer = new Utf8JsonWriter(_buffer, new JsonWriterOptions
        {
            Indented = false,
            SkipValidation = true // We control the input structure
        });

        WriteNode(node, writer);
        writer.Flush();

        // Return a copy to allow buffer reuse
        return _buffer.WrittenSpan.ToArray();
    }

    /// <summary>
    /// Writes a JsonNode to the given Utf8JsonWriter with canonical key ordering.
    /// </summary>
    private static void WriteNode(JsonNode? node, Utf8JsonWriter writer)
    {
        switch (node)
        {
            case null:
                writer.WriteNullValue();
                break;

            case JsonObject obj:
                WriteObject(obj, writer);
                break;

            case JsonArray arr:
                WriteArray(arr, writer);
                break;

            case JsonValue val:
                WriteValue(val, writer);
                break;
        }
    }

    /// <summary>
    /// Writes a JsonObject with keys sorted lexicographically.
    /// </summary>
    private static void WriteObject(JsonObject obj, Utf8JsonWriter writer)
    {
        writer.WriteStartObject();

        // CRITICAL: Sort keys lexicographically for determinism
        var sortedKeys = obj
            .Select(p => p.Key)
            .OrderBy(k => k, StringComparer.Ordinal);

        foreach (var key in sortedKeys)
        {
            writer.WritePropertyName(key);
            WriteNode(obj[key], writer);
        }

        writer.WriteEndObject();
    }

    /// <summary>
    /// Writes a JsonArray (order preserved).
    /// </summary>
    private static void WriteArray(JsonArray arr, Utf8JsonWriter writer)
    {
        writer.WriteStartArray();

        foreach (var item in arr)
        {
            WriteNode(item, writer);
        }

        writer.WriteEndArray();
    }

    /// <summary>
    /// Writes a JsonValue using its underlying JsonElement for consistent formatting.
    /// </summary>
    private static void WriteValue(JsonValue val, Utf8JsonWriter writer)
    {
        // Try to get the underlying JsonElement for consistent serialization
        if (val.TryGetValue<JsonElement>(out var element))
        {
            element.WriteTo(writer);
            return;
        }

        // Fall back to writing based on the actual value type
        if (val.TryGetValue<string>(out var stringValue))
        {
            writer.WriteStringValue(stringValue);
        }
        else if (val.TryGetValue<bool>(out var boolValue))
        {
            writer.WriteBooleanValue(boolValue);
        }
        else if (val.TryGetValue<int>(out var intValue))
        {
            writer.WriteNumberValue(intValue);
        }
        else if (val.TryGetValue<long>(out var longValue))
        {
            writer.WriteNumberValue(longValue);
        }
        else if (val.TryGetValue<double>(out var doubleValue))
        {
            writer.WriteNumberValue(doubleValue);
        }
        else if (val.TryGetValue<decimal>(out var decimalValue))
        {
            writer.WriteNumberValue(decimalValue);
        }
        else
        {
            // Last resort: get the raw text representation
            var rawValue = val.ToJsonString();
            using var doc = JsonDocument.Parse(rawValue);
            doc.RootElement.WriteTo(writer);
        }
    }

    /// <summary>
    /// Writes a JsonNode directly to a span, returning the bytes written.
    /// </summary>
    public static int WriteTo(JsonNode? node, Span<byte> destination, out int bytesWritten)
    {
        var buffer = new ArrayBufferWriter<byte>(destination.Length);
        using var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions
        {
            Indented = false,
            SkipValidation = true
        });

        WriteNode(node, writer);
        writer.Flush();

        if (buffer.WrittenCount > destination.Length)
        {
            bytesWritten = 0;
            return buffer.WrittenCount;
        }

        buffer.WrittenSpan.CopyTo(destination);
        bytesWritten = buffer.WrittenCount;
        return buffer.WrittenCount;
    }
}
