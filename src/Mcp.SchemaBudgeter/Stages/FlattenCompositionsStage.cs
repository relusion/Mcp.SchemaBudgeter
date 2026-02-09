using System.Text.Json.Nodes;
using Mcp.SchemaBudgeter.Internal;
using Mcp.SchemaBudgeter.Pipeline;
using Mcp.SchemaBudgeter.Serialization;

namespace Mcp.SchemaBudgeter.Stages;

/// <summary>
/// Pipeline stage that flattens single-element composition keywords (anyOf, oneOf, allOf).
/// </summary>
internal sealed class FlattenCompositionsStage : IBudgetStage
{
    private static readonly string[] CompositionKeywords = { "allOf", "anyOf", "oneOf" };

    public string Name => "FlattenCompositions";
    public bool AlwaysRun => false;

    public StageResult Execute(StageContext context)
    {
        if (context.Schema is not JsonObject rootObject)
        {
            return new StageResult
            {
                Schema = context.Schema,
                OutputUtf8 = context.SchemaUtf8,
                OutputSize = context.SchemaUtf8.Length,
                Applied = false
            };
        }

        var pointer = new JsonPointerBuilder();
        var anyFlattened = false;

        var transformed = TransformObject(rootObject, context.Report, pointer, ref anyFlattened);

        if (!anyFlattened)
        {
            return new StageResult
            {
                Schema = context.Schema,
                OutputUtf8 = context.SchemaUtf8,
                OutputSize = context.SchemaUtf8.Length,
                Applied = false
            };
        }

        var writer = new CanonicalJsonWriter();
        var outputBytes = writer.Write(transformed);

        return new StageResult
        {
            Schema = transformed,
            OutputUtf8 = outputBytes,
            OutputSize = outputBytes.Length,
            Applied = true
        };
    }

    private JsonObject TransformObject(
        JsonObject source,
        ChangeReportBuilder report,
        JsonPointerBuilder pointer,
        ref bool anyFlattened)
    {
        // First check if this object itself can be flattened
        var flattened = TryFlattenComposition(source, report, pointer, out var flattenedResult);
        if (flattened && flattenedResult is JsonObject flattenedObj)
        {
            anyFlattened = true;
            // Recursively transform the flattened result
            return TransformObject(flattenedObj, report, pointer, ref anyFlattened);
        }

        // Build new object with transformed children
        var result = new JsonObject();
        var keys = source.Select(p => p.Key).OrderBy(k => k, StringComparer.Ordinal).ToList();

        foreach (var key in keys)
        {
            var value = source[key];
            var childPointer = pointer.Append(key);

            result[key] = value switch
            {
                JsonObject obj => TransformObject(obj, report, childPointer, ref anyFlattened),
                JsonArray arr => TransformArray(arr, report, childPointer, ref anyFlattened),
                _ => value?.DeepClone()
            };
        }

        return result;
    }

    private JsonArray TransformArray(
        JsonArray source,
        ChangeReportBuilder report,
        JsonPointerBuilder pointer,
        ref bool anyFlattened)
    {
        var result = new JsonArray();

        for (var i = 0; i < source.Count; i++)
        {
            var item = source[i];
            var childPointer = pointer.Append(i);

            var transformed = item switch
            {
                JsonObject obj => TransformObject(obj, report, childPointer, ref anyFlattened),
                JsonArray arr => TransformArray(arr, report, childPointer, ref anyFlattened),
                _ => item?.DeepClone()
            };

            result.Add(transformed);
        }

        return result;
    }

    /// <summary>
    /// Attempts to flatten a single-element composition.
    /// Returns true if flattening occurred.
    /// </summary>
    private bool TryFlattenComposition(
        JsonObject source,
        ChangeReportBuilder report,
        JsonPointerBuilder pointer,
        out JsonNode? result)
    {
        result = null;

        foreach (var keyword in CompositionKeywords)
        {
            if (!source.TryGetPropertyValue(keyword, out var compositionNode))
            {
                continue;
            }

            // Must be an array with exactly one element
            if (compositionNode is not JsonArray compositionArray || compositionArray.Count != 1)
            {
                continue;
            }

            // The wrapper object should have minimal keys (just the composition keyword)
            // Allow flattening if the only keys are the composition keyword or other annotation-like keys
            if (!CanFlatten(source, keyword))
            {
                continue;
            }

            var singleElement = compositionArray[0];
            if (singleElement is null)
            {
                continue;
            }

            // Record the flattening
            report.AddCompositionFlattened(pointer.Path, keyword);

            // Merge any remaining meaningful keys from the wrapper into the unwrapped element
            result = MergeIntoElement(source, keyword, singleElement);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Determines if an object can be safely flattened.
    /// An object can be flattened if it has no structural keys other than the composition keyword.
    /// </summary>
    private static bool CanFlatten(JsonObject source, string compositionKeyword)
    {
        foreach (var prop in source)
        {
            if (prop.Key == compositionKeyword)
            {
                continue;
            }

            // If there are any structural keywords, don't flatten
            if (KeywordClassification.StructuralKeywords.Contains(prop.Key))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Merges remaining keys from the wrapper into the unwrapped element.
    /// </summary>
    private static JsonNode MergeIntoElement(JsonObject wrapper, string compositionKeyword, JsonNode element)
    {
        if (element is not JsonObject elementObj)
        {
            // Can't merge into non-object, just return the element
            return element.DeepClone();
        }

        var result = new JsonObject();

        // First, add all keys from the element
        foreach (var prop in elementObj)
        {
            result[prop.Key] = prop.Value?.DeepClone();
        }

        // Then add any annotation keys from the wrapper that aren't in the element
        foreach (var prop in wrapper)
        {
            if (prop.Key == compositionKeyword)
            {
                continue;
            }

            // Only add if not already present in the element
            if (!result.ContainsKey(prop.Key))
            {
                result[prop.Key] = prop.Value?.DeepClone();
            }
        }

        return result;
    }
}
