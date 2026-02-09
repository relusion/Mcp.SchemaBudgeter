using System.Text.Json.Nodes;
using Mcp.SchemaBudgeter.Internal;
using Mcp.SchemaBudgeter.Pipeline;
using Mcp.SchemaBudgeter.Serialization;

namespace Mcp.SchemaBudgeter.Stages;

/// <summary>
/// Pipeline stage that removes deep content beyond a specified depth.
/// More aggressive than TrimDescriptionsStage - removes descriptions and
/// simplifies deeply nested schemas.
/// </summary>
internal sealed class RemoveDeepContentStage : IBudgetStage
{
    private readonly int _maxDepth;

    public string Name => $"RemoveDeepContent (depth > {_maxDepth})";
    public bool AlwaysRun => false;

    /// <summary>
    /// Initializes a new instance with the specified maximum depth.
    /// </summary>
    /// <param name="maxDepth">Maximum depth to preserve content. Content beyond this depth is removed.</param>
    public RemoveDeepContentStage(int maxDepth = 2)
    {
        _maxDepth = maxDepth;
    }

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
        var anyRemoved = false;

        var transformed = TransformObject(rootObject, context.Report, pointer, depth: 0, ref anyRemoved);

        if (!anyRemoved)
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
        int depth,
        ref bool anyRemoved)
    {
        var result = new JsonObject();
        var keys = source.Select(p => p.Key).OrderBy(k => k, StringComparer.Ordinal).ToList();

        foreach (var key in keys)
        {
            var value = source[key];
            var childPointer = pointer.Append(key);

            // Remove descriptions at deep levels
            if (key == "description" && depth > _maxDepth)
            {
                if (value is JsonValue descValue && descValue.TryGetValue<string>(out var desc))
                {
                    report.AddStringTruncation(childPointer.Path, desc.Length, 0, DescriptionStrategy.Remove);
                    anyRemoved = true;
                }
                continue; // Skip adding to result
            }

            // Remove default values at deep levels
            if (key == "default" && depth > _maxDepth)
            {
                anyRemoved = true;
                continue;
            }

            // Remove examples at deep levels
            if (key == "examples" && depth > _maxDepth)
            {
                anyRemoved = true;
                continue;
            }

            result[key] = value switch
            {
                JsonObject obj => TransformObject(obj, report, childPointer, depth + 1, ref anyRemoved),
                JsonArray arr => TransformArray(arr, report, childPointer, depth + 1, ref anyRemoved),
                _ => value?.DeepClone()
            };
        }

        return result;
    }

    private JsonArray TransformArray(
        JsonArray source,
        ChangeReportBuilder report,
        JsonPointerBuilder pointer,
        int depth,
        ref bool anyRemoved)
    {
        var result = new JsonArray();

        for (var i = 0; i < source.Count; i++)
        {
            var item = source[i];
            var childPointer = pointer.Append(i);

            var transformed = item switch
            {
                JsonObject obj => TransformObject(obj, report, childPointer, depth + 1, ref anyRemoved),
                JsonArray arr => TransformArray(arr, report, childPointer, depth + 1, ref anyRemoved),
                _ => item?.DeepClone()
            };

            result.Add(transformed);
        }

        return result;
    }
}
