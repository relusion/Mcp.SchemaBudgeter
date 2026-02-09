namespace Mcp.SchemaBudgeter.Serialization;

/// <summary>
/// Classifies JSON Schema keywords as structural (validation) or annotation (metadata).
/// </summary>
/// <remarks>
/// <para>
/// Structural keywords affect validation semantics and must be preserved.
/// Annotation keywords are metadata that can be safely removed to reduce size.
/// </para>
/// <para>
/// Supports JSON Schema Draft 4, 6, 7, 2019-09, and 2020-12.
/// </para>
/// </remarks>
internal static class KeywordClassification
{
    /// <summary>
    /// Structural keywords - NEVER remove unless PreserveValidationSemantics = false.
    /// These keywords affect JSON Schema validation behavior.
    /// </summary>
    public static readonly HashSet<string> StructuralKeywords = new(StringComparer.Ordinal)
    {
        // Core
        "type", "enum", "const",

        // Object keywords
        "properties", "patternProperties", "additionalProperties",
        "required", "propertyNames",
        "minProperties", "maxProperties",
        "unevaluatedProperties", // 2019-09+

        // Array keywords
        "items", "prefixItems", "additionalItems",
        "contains", "minContains", "maxContains",
        "minItems", "maxItems", "uniqueItems",
        "unevaluatedItems", // 2019-09+

        // String keywords
        "minLength", "maxLength", "pattern", "format",

        // Number keywords
        "minimum", "maximum", "exclusiveMinimum", "exclusiveMaximum",
        "multipleOf",

        // Composition
        "allOf", "anyOf", "oneOf", "not",
        "if", "then", "else",

        // References
        "$ref", "$defs", "definitions", "$dynamicRef", "$dynamicAnchor",
        "$id", "$schema", "$vocabulary", "$anchor",

        // Dependent schemas
        "dependentSchemas", "dependentRequired"
    };

    /// <summary>
    /// Annotation keywords - safe to remove without affecting validation.
    /// </summary>
    public static readonly HashSet<string> AnnotationKeywords = new(StringComparer.Ordinal)
    {
        "title",
        "description",
        "default",
        "examples",
        "$comment",
        "comment", // Legacy non-standard
        "deprecated",
        "readOnly",
        "writeOnly",
        "contentMediaType",
        "contentEncoding",
        "contentSchema"
    };

    /// <summary>
    /// Keywords that are safe to remove only in Safe profile (most conservative).
    /// </summary>
    public static readonly HashSet<string> SafeRemovableAnnotations = new(StringComparer.Ordinal)
    {
        "title",
        "$comment",
        "comment",
        "examples"
    };

    /// <summary>
    /// Determines if a key is a structural keyword.
    /// </summary>
    public static bool IsStructural(string key)
    {
        return StructuralKeywords.Contains(key);
    }

    /// <summary>
    /// Determines if a key is an annotation keyword.
    /// </summary>
    public static bool IsAnnotation(string key)
    {
        return AnnotationKeywords.Contains(key);
    }

    /// <summary>
    /// Determines if a key matches the custom metadata pattern (x-* or x_*).
    /// </summary>
    public static bool IsCustomMetadata(string key)
    {
        return key.StartsWith("x-", StringComparison.Ordinal) ||
               key.StartsWith("x_", StringComparison.Ordinal);
    }

    /// <summary>
    /// Determines if a key should be removed based on the removal options.
    /// </summary>
    /// <param name="key">The JSON key to check.</param>
    /// <param name="options">The annotation removal options.</param>
    /// <param name="preserveValidationSemantics">Whether validation semantics must be preserved.</param>
    /// <returns>True if the key should be removed; otherwise, false.</returns>
    public static bool ShouldRemoveKey(
        string key,
        AnnotationRemovalOptions options,
        bool preserveValidationSemantics)
    {
        // Never remove structural keywords when preserving validation semantics
        if (preserveValidationSemantics && IsStructural(key))
        {
            return false;
        }

        // Never remove explicitly preserved keys
        if (options.PreserveKeys.Contains(key))
        {
            return false;
        }

        // Check custom filter first (user override)
        if (options.CustomKeyFilter is not null)
        {
            try
            {
                if (options.CustomKeyFilter(key))
                {
                    return true;
                }
            }
            catch
            {
                // CustomKeyFilter exceptions are handled at a higher level
                throw;
            }
        }

        // Check known annotation keywords
        return key switch
        {
            "title" => options.RemoveTitle,
            "examples" => options.RemoveExamples,
            "default" => options.RemoveDefault,
            "deprecated" => options.RemoveDeprecated,
            "readOnly" => options.RemoveReadWriteOnly,
            "writeOnly" => options.RemoveReadWriteOnly,
            "$comment" => options.RemoveComments,
            "comment" => options.RemoveComments,
            "contentMediaType" => true, // Always remove content-related
            "contentEncoding" => true,
            "contentSchema" => true,
            _ => IsCustomMetadata(key) && options.RemoveCustomXKeys
        };
    }

    /// <summary>
    /// Determines if a key should be removed in Safe profile (most conservative).
    /// </summary>
    public static bool ShouldRemoveKeySafeOnly(string key, AnnotationRemovalOptions options)
    {
        // Never remove structural keywords
        if (IsStructural(key))
        {
            return false;
        }

        // Never remove explicitly preserved keys
        if (options.PreserveKeys.Contains(key))
        {
            return false;
        }

        // Safe profile only removes: title, $comment, comment, examples, x-* keys
        return key switch
        {
            "title" => options.RemoveTitle,
            "$comment" => options.RemoveComments,
            "comment" => options.RemoveComments,
            "examples" => options.RemoveExamples,
            _ => IsCustomMetadata(key) && options.RemoveCustomXKeys
        };
    }
}
