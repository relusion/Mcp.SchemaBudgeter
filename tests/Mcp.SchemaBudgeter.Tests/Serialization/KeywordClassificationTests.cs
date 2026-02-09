using Mcp.SchemaBudgeter.Serialization;

namespace Mcp.SchemaBudgeter.Tests.Serialization;

public class KeywordClassificationTests
{
    [Theory]
    [InlineData("type")]
    [InlineData("properties")]
    [InlineData("required")]
    [InlineData("items")]
    [InlineData("additionalProperties")]
    [InlineData("enum")]
    [InlineData("const")]
    [InlineData("anyOf")]
    [InlineData("oneOf")]
    [InlineData("allOf")]
    [InlineData("not")]
    [InlineData("$ref")]
    [InlineData("$defs")]
    [InlineData("definitions")]
    [InlineData("minimum")]
    [InlineData("maximum")]
    [InlineData("pattern")]
    [InlineData("minLength")]
    [InlineData("maxLength")]
    [InlineData("if")]
    [InlineData("then")]
    [InlineData("else")]
    public void IsStructural_ReturnsTrue_ForStructuralKeywords(string keyword)
    {
        Assert.True(KeywordClassification.IsStructural(keyword));
    }

    [Theory]
    [InlineData("title")]
    [InlineData("description")]
    [InlineData("examples")]
    [InlineData("default")]
    [InlineData("$comment")]
    [InlineData("deprecated")]
    [InlineData("readOnly")]
    [InlineData("writeOnly")]
    public void IsAnnotation_ReturnsTrue_ForAnnotationKeywords(string keyword)
    {
        Assert.True(KeywordClassification.IsAnnotation(keyword));
    }

    [Theory]
    [InlineData("x-custom")]
    [InlineData("x-internal-id")]
    [InlineData("x_custom")]
    [InlineData("x_internal_id")]
    public void IsCustomMetadata_ReturnsTrue_ForXPrefixedKeys(string key)
    {
        Assert.True(KeywordClassification.IsCustomMetadata(key));
    }

    [Theory]
    [InlineData("xtype")]
    [InlineData("extra")]
    [InlineData("xyz")]
    public void IsCustomMetadata_ReturnsFalse_ForNonXPrefixedKeys(string key)
    {
        Assert.False(KeywordClassification.IsCustomMetadata(key));
    }

    [Fact]
    public void ShouldRemoveKey_ReturnsFalse_ForStructuralKeywords_WhenPreserving()
    {
        var options = new AnnotationRemovalOptions { RemoveTitle = true };

        Assert.False(KeywordClassification.ShouldRemoveKey("type", options, preserveValidationSemantics: true));
        Assert.False(KeywordClassification.ShouldRemoveKey("properties", options, preserveValidationSemantics: true));
        Assert.False(KeywordClassification.ShouldRemoveKey("$ref", options, preserveValidationSemantics: true));
    }

    [Fact]
    public void ShouldRemoveKey_ReturnsTrue_ForAnnotations_WhenConfigured()
    {
        var options = new AnnotationRemovalOptions
        {
            RemoveTitle = true,
            RemoveExamples = true,
            RemoveComments = true
        };

        Assert.True(KeywordClassification.ShouldRemoveKey("title", options, preserveValidationSemantics: true));
        Assert.True(KeywordClassification.ShouldRemoveKey("examples", options, preserveValidationSemantics: true));
        Assert.True(KeywordClassification.ShouldRemoveKey("$comment", options, preserveValidationSemantics: true));
    }

    [Fact]
    public void ShouldRemoveKey_ReturnsFalse_ForPreservedKeys()
    {
        var options = new AnnotationRemovalOptions
        {
            RemoveTitle = true,
            PreserveKeys = new HashSet<string> { "title" }
        };

        Assert.False(KeywordClassification.ShouldRemoveKey("title", options, preserveValidationSemantics: true));
    }

    [Fact]
    public void ShouldRemoveKey_ReturnsFalse_ForDefault_ByDefault()
    {
        var options = new AnnotationRemovalOptions(); // RemoveDefault = false by default

        Assert.False(KeywordClassification.ShouldRemoveKey("default", options, preserveValidationSemantics: true));
    }

    [Fact]
    public void ShouldRemoveKeySafeOnly_OnlyRemovesSafeAnnotations()
    {
        var options = new AnnotationRemovalOptions
        {
            RemoveTitle = true,
            RemoveExamples = true,
            RemoveComments = true,
            RemoveCustomXKeys = true
        };

        // Safe to remove
        Assert.True(KeywordClassification.ShouldRemoveKeySafeOnly("title", options));
        Assert.True(KeywordClassification.ShouldRemoveKeySafeOnly("examples", options));
        Assert.True(KeywordClassification.ShouldRemoveKeySafeOnly("$comment", options));
        Assert.True(KeywordClassification.ShouldRemoveKeySafeOnly("x-custom", options));

        // Not removed in safe mode
        Assert.False(KeywordClassification.ShouldRemoveKeySafeOnly("description", options));
        Assert.False(KeywordClassification.ShouldRemoveKeySafeOnly("default", options));
        Assert.False(KeywordClassification.ShouldRemoveKeySafeOnly("deprecated", options));
    }
}
