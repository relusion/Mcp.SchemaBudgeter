using System.Text.Json.Nodes;
using Mcp.SchemaBudgeter.Internal;
using Mcp.SchemaBudgeter.Pipeline;
using Mcp.SchemaBudgeter.Serialization;

namespace Mcp.SchemaBudgeter.Stages;

/// <summary>
/// Pipeline stage that removes annotation keywords from the schema.
/// </summary>
internal sealed class RemoveAnnotationsStage : IBudgetStage
{
    private readonly bool _safeOnly;

    public string Name => _safeOnly ? "RemoveAnnotations (Safe)" : "RemoveAnnotations";
    public bool AlwaysRun => false;

    /// <summary>
    /// Initializes a new instance of the <see cref="RemoveAnnotationsStage"/> class.
    /// </summary>
    /// <param name="safeOnly">If true, only remove the safest annotations (title, comments, examples).</param>
    public RemoveAnnotationsStage(bool safeOnly = false)
    {
        _safeOnly = safeOnly;
    }

    public StageResult Execute(StageContext context)
    {
        if (context.Schema is not JsonObject rootObject)
        {
            // Not an object, nothing to remove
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

        var transformedRoot = TransformObject(
            rootObject,
            context.Options.Annotations,
            context.Options.PreserveValidationSemantics,
            context.Report,
            pointer,
            ref anyRemoved);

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
        var outputBytes = writer.Write(transformedRoot);

        return new StageResult
        {
            Schema = transformedRoot,
            OutputUtf8 = outputBytes,
            OutputSize = outputBytes.Length,
            Applied = true
        };
    }

    private JsonObject TransformObject(
        JsonObject source,
        AnnotationRemovalOptions options,
        bool preserveValidationSemantics,
        ChangeReportBuilder report,
        JsonPointerBuilder pointer,
        ref bool anyRemoved)
    {
        var result = new JsonObject();

        // Get keys sorted for determinism
        var keys = source.Select(p => p.Key).OrderBy(k => k, StringComparer.Ordinal).ToList();

        foreach (var key in keys)
        {
            var shouldRemove = _safeOnly
                ? KeywordClassification.ShouldRemoveKeySafeOnly(key, options)
                : KeywordClassification.ShouldRemoveKey(key, options, preserveValidationSemantics);

            if (shouldRemove)
            {
                report.AddKeyRemoval(pointer.Append(key).Path, key);
                anyRemoved = true;
                continue;
            }

            var value = source[key];
            var childPointer = pointer.Append(key);

            result[key] = value switch
            {
                JsonObject obj => TransformObject(obj, options, preserveValidationSemantics, report, childPointer, ref anyRemoved),
                JsonArray arr => TransformArray(arr, options, preserveValidationSemantics, report, childPointer, ref anyRemoved),
                _ => value?.DeepClone()
            };
        }

        return result;
    }

    private JsonArray TransformArray(
        JsonArray source,
        AnnotationRemovalOptions options,
        bool preserveValidationSemantics,
        ChangeReportBuilder report,
        JsonPointerBuilder pointer,
        ref bool anyRemoved)
    {
        var result = new JsonArray();

        for (var i = 0; i < source.Count; i++)
        {
            var item = source[i];
            var childPointer = pointer.Append(i);

            var transformedItem = item switch
            {
                JsonObject obj => TransformObject(obj, options, preserveValidationSemantics, report, childPointer, ref anyRemoved),
                JsonArray arr => TransformArray(arr, options, preserveValidationSemantics, report, childPointer, ref anyRemoved),
                _ => item?.DeepClone()
            };

            result.Add(transformedItem);
        }

        return result;
    }
}
