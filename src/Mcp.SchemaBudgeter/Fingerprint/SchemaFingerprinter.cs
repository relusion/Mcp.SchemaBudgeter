using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Mcp.SchemaBudgeter.Serialization;

namespace Mcp.SchemaBudgeter.Fingerprint;

/// <summary>
/// Computes structural fingerprints for JSON Schema documents.
/// </summary>
internal static class SchemaFingerprinter
{
    /// <summary>
    /// Computes a fingerprint for the given schema.
    /// </summary>
    /// <param name="schema">The schema to fingerprint.</param>
    /// <param name="options">Options controlling which elements to include.</param>
    /// <returns>A Base64-encoded SHA-256 hash of the canonical shape string.</returns>
    public static string Compute(JsonNode schema, FingerprintOptions options)
    {
        var shapeString = BuildShapeString(schema, options);
        var utf8Bytes = Encoding.UTF8.GetBytes(shapeString);
        var hashBytes = SHA256.HashData(utf8Bytes);
        return Convert.ToBase64String(hashBytes);
    }

    /// <summary>
    /// Builds a canonical shape string representing the schema's structure.
    /// </summary>
    private static string BuildShapeString(JsonNode schema, FingerprintOptions options)
    {
        var builder = new StringBuilder();
        AppendNode(schema, options, builder);
        return builder.ToString();
    }

    private static void AppendNode(JsonNode? node, FingerprintOptions options, StringBuilder builder)
    {
        switch (node)
        {
            case JsonObject obj:
                AppendObject(obj, options, builder);
                break;
            case JsonArray arr:
                AppendArray(arr, options, builder);
                break;
            case JsonValue val:
                AppendValue(val, builder);
                break;
            case null:
                builder.Append("null");
                break;
        }
    }

    private static void AppendObject(JsonObject obj, FingerprintOptions options, StringBuilder builder)
    {
        builder.Append('{');

        // Get keys to include, sorted for determinism
        var keys = obj
            .Where(p => ShouldIncludeKey(p.Key, options))
            .Select(p => p.Key)
            .OrderBy(k => k, StringComparer.Ordinal)
            .ToList();

        var first = true;
        foreach (var key in keys)
        {
            if (!first)
            {
                builder.Append(',');
            }
            first = false;

            // Key names
            builder.Append('"');
            builder.Append(key);
            builder.Append("\":");

            var value = obj[key];

            // Special handling for certain keys
            if (key == "properties" && value is JsonObject propsObj && options.IncludePropertyNames)
            {
                // Include property names but recursively process nested schemas
                AppendPropertiesWithNames(propsObj, options, builder);
            }
            else if (key == "required" && value is JsonArray reqArr && options.IncludeRequiredSet)
            {
                AppendRequiredSet(reqArr, builder);
            }
            else if (key == "type" && options.IncludeTypes)
            {
                AppendNode(value, options, builder);
            }
            else
            {
                AppendNode(value, options, builder);
            }
        }

        builder.Append('}');
    }

    private static void AppendPropertiesWithNames(JsonObject propsObj, FingerprintOptions options, StringBuilder builder)
    {
        builder.Append('{');

        var keys = propsObj
            .Select(p => p.Key)
            .OrderBy(k => k, StringComparer.Ordinal)
            .ToList();

        var first = true;
        foreach (var key in keys)
        {
            if (!first)
            {
                builder.Append(',');
            }
            first = false;

            builder.Append('"');
            builder.Append(key);
            builder.Append("\":");

            AppendNode(propsObj[key], options, builder);
        }

        builder.Append('}');
    }

    private static void AppendRequiredSet(JsonArray reqArr, StringBuilder builder)
    {
        builder.Append('[');

        // Sort required properties for determinism
        var items = reqArr
            .Where(n => n is JsonValue)
            .Select(n => n!.GetValue<string>())
            .OrderBy(s => s, StringComparer.Ordinal)
            .ToList();

        var first = true;
        foreach (var item in items)
        {
            if (!first)
            {
                builder.Append(',');
            }
            first = false;

            builder.Append('"');
            builder.Append(item);
            builder.Append('"');
        }

        builder.Append(']');
    }

    private static void AppendArray(JsonArray arr, FingerprintOptions options, StringBuilder builder)
    {
        builder.Append('[');

        var first = true;
        foreach (var item in arr)
        {
            if (!first)
            {
                builder.Append(',');
            }
            first = false;

            AppendNode(item, options, builder);
        }

        builder.Append(']');
    }

    private static void AppendValue(JsonValue val, StringBuilder builder)
    {
        if (val.TryGetValue<string>(out var str))
        {
            builder.Append('"');
            builder.Append(str);
            builder.Append('"');
        }
        else if (val.TryGetValue<bool>(out var b))
        {
            builder.Append(b ? "true" : "false");
        }
        else if (val.TryGetValue<long>(out var l))
        {
            builder.Append(l);
        }
        else if (val.TryGetValue<double>(out var d))
        {
            builder.Append(d);
        }
        else
        {
            builder.Append("null");
        }
    }

    private static bool ShouldIncludeKey(string key, FingerprintOptions options)
    {
        // Always exclude annotations if configured
        if (options.IgnoreAnnotations && KeywordClassification.AnnotationKeywords.Contains(key))
        {
            return false;
        }

        // Check specific options
        if (key == "required" && !options.IncludeRequiredSet)
        {
            return false;
        }

        if (key == "type" && !options.IncludeTypes)
        {
            return false;
        }

        // Include structural keywords by default
        return true;
    }
}
