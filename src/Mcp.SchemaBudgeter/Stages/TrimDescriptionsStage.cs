using System.Text.Json.Nodes;
using Mcp.SchemaBudgeter.Description;
using Mcp.SchemaBudgeter.Internal;
using Mcp.SchemaBudgeter.Pipeline;
using Mcp.SchemaBudgeter.Serialization;

namespace Mcp.SchemaBudgeter.Stages;

/// <summary>
/// Pipeline stage that trims or removes description values.
/// </summary>
internal sealed class TrimDescriptionsStage : IBudgetStage
{
    private readonly DescriptionStrategy _strategy;

    public string Name => $"TrimDescriptions ({_strategy})";
    public bool AlwaysRun => false;

    /// <summary>
    /// Initializes a new instance of the <see cref="TrimDescriptionsStage"/> class.
    /// </summary>
    /// <param name="strategy">The strategy to use for processing descriptions.</param>
    public TrimDescriptionsStage(DescriptionStrategy strategy)
    {
        _strategy = strategy;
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

        var effectiveStrategy = GetEffectiveStrategy(context.Options);

        if (effectiveStrategy == DescriptionStrategy.Keep)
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
        var anyModified = false;

        var transformedRoot = TransformObject(
            rootObject,
            context.Options.Description,
            effectiveStrategy,
            context.Report,
            pointer,
            depth: 0,
            ref anyModified);

        if (!anyModified)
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

    private DescriptionStrategy GetEffectiveStrategy(SchemaBudgetOptions options)
    {
        // User explicitly set strategy?
        if (options.Description.Strategy != DescriptionStrategy.Default)
        {
            return options.Description.Strategy;
        }

        // Use stage's configured strategy (based on profile)
        return _strategy;
    }

    private JsonObject TransformObject(
        JsonObject source,
        DescriptionBudgetOptions options,
        DescriptionStrategy strategy,
        ChangeReportBuilder report,
        JsonPointerBuilder pointer,
        int depth,
        ref bool anyModified)
    {
        var result = new JsonObject();

        // Get keys sorted for determinism
        var keys = source.Select(p => p.Key).OrderBy(k => k, StringComparer.Ordinal).ToList();

        foreach (var key in keys)
        {
            var value = source[key];
            var childPointer = pointer.Append(key);

            if (key == "description" && value is JsonValue descValue)
            {
                var processed = ProcessDescription(
                    descValue,
                    options,
                    strategy,
                    report,
                    childPointer,
                    depth,
                    out var wasModified);

                if (processed is not null)
                {
                    result[key] = processed;
                }

                if (wasModified)
                {
                    anyModified = true;
                }
                continue;
            }

            result[key] = value switch
            {
                JsonObject obj => TransformObject(obj, options, strategy, report, childPointer, depth + 1, ref anyModified),
                JsonArray arr => TransformArray(arr, options, strategy, report, childPointer, depth + 1, ref anyModified),
                _ => value?.DeepClone()
            };
        }

        return result;
    }

    private JsonArray TransformArray(
        JsonArray source,
        DescriptionBudgetOptions options,
        DescriptionStrategy strategy,
        ChangeReportBuilder report,
        JsonPointerBuilder pointer,
        int depth,
        ref bool anyModified)
    {
        var result = new JsonArray();

        for (var i = 0; i < source.Count; i++)
        {
            var item = source[i];
            var childPointer = pointer.Append(i);

            var transformedItem = item switch
            {
                JsonObject obj => TransformObject(obj, options, strategy, report, childPointer, depth + 1, ref anyModified),
                JsonArray arr => TransformArray(arr, options, strategy, report, childPointer, depth + 1, ref anyModified),
                _ => item?.DeepClone()
            };

            result.Add(transformedItem);
        }

        return result;
    }

    private JsonNode? ProcessDescription(
        JsonValue descValue,
        DescriptionBudgetOptions options,
        DescriptionStrategy strategy,
        ChangeReportBuilder report,
        JsonPointerBuilder pointer,
        int depth,
        out bool wasModified)
    {
        wasModified = false;

        // Try to get string value
        if (!descValue.TryGetValue<string>(out var description))
        {
            return descValue.DeepClone();
        }

        // Check depth-based removal
        if (depth > options.MaxDepthToKeep && strategy != DescriptionStrategy.Keep)
        {
            report.AddStringTruncation(pointer.Path, description.Length, 0, DescriptionStrategy.Remove);
            wasModified = true;
            return null; // Remove the description
        }

        // Check root description preservation
        if (depth == 0 && options.KeepRootDescription && strategy != DescriptionStrategy.Remove)
        {
            return descValue.DeepClone();
        }

        switch (strategy)
        {
            case DescriptionStrategy.Remove:
                report.AddStringTruncation(pointer.Path, description.Length, 0, DescriptionStrategy.Remove);
                wasModified = true;
                return null;

            case DescriptionStrategy.FirstSentence:
                var normalized = WhitespaceNormalizer.Normalize(description);
                var firstSentence = SentenceExtractor.ExtractFirst(normalized, options.MaxChars);
                if (firstSentence != description)
                {
                    report.AddStringTruncation(pointer.Path, description.Length, firstSentence.Length, DescriptionStrategy.FirstSentence);
                    wasModified = true;
                    return JsonValue.Create(firstSentence);
                }
                return descValue.DeepClone();

            case DescriptionStrategy.Truncate:
                var normalizedTrunc = WhitespaceNormalizer.Normalize(description);
                var truncated = WordBoundaryTruncator.Truncate(normalizedTrunc, options.MaxChars);
                if (truncated != description)
                {
                    report.AddStringTruncation(pointer.Path, description.Length, truncated.Length, DescriptionStrategy.Truncate);
                    wasModified = true;
                    return JsonValue.Create(truncated);
                }
                return descValue.DeepClone();

            default:
                return descValue.DeepClone();
        }
    }
}
