using System.Text.Json.Nodes;
using Mcp.SchemaBudgeter.Fingerprint;

namespace Mcp.SchemaBudgeter.Tests.Fingerprint;

public class SchemaFingerprinterTests
{
    [Fact]
    public void Compute_ProducesStableFingerprint()
    {
        var schema = JsonNode.Parse("""{"type": "string"}""")!;
        var options = new FingerprintOptions();

        var fp1 = SchemaFingerprinter.Compute(schema, options);
        var fp2 = SchemaFingerprinter.Compute(schema, options);

        Assert.Equal(fp1, fp2);
    }

    [Fact]
    public void Compute_SameStructure_SameFingerprint()
    {
        var schema1 = JsonNode.Parse("""{"type": "object", "properties": {"name": {"type": "string"}}}""")!;
        var schema2 = JsonNode.Parse("""{"properties": {"name": {"type": "string"}}, "type": "object"}""")!;
        var options = new FingerprintOptions();

        var fp1 = SchemaFingerprinter.Compute(schema1, options);
        var fp2 = SchemaFingerprinter.Compute(schema2, options);

        Assert.Equal(fp1, fp2);
    }

    [Fact]
    public void Compute_DifferentTypes_DifferentFingerprint()
    {
        var schema1 = JsonNode.Parse("""{"type": "string"}""")!;
        var schema2 = JsonNode.Parse("""{"type": "number"}""")!;
        var options = new FingerprintOptions();

        var fp1 = SchemaFingerprinter.Compute(schema1, options);
        var fp2 = SchemaFingerprinter.Compute(schema2, options);

        Assert.NotEqual(fp1, fp2);
    }

    [Fact]
    public void Compute_DifferentProperties_DifferentFingerprint()
    {
        var schema1 = JsonNode.Parse("""{"type": "object", "properties": {"name": {"type": "string"}}}""")!;
        var schema2 = JsonNode.Parse("""{"type": "object", "properties": {"age": {"type": "string"}}}""")!;
        var options = new FingerprintOptions();

        var fp1 = SchemaFingerprinter.Compute(schema1, options);
        var fp2 = SchemaFingerprinter.Compute(schema2, options);

        Assert.NotEqual(fp1, fp2);
    }

    [Fact]
    public void Compute_IgnoresAnnotations_WhenConfigured()
    {
        var schema1 = JsonNode.Parse("""{"type": "string", "description": "A string value"}""")!;
        var schema2 = JsonNode.Parse("""{"type": "string", "description": "Different description"}""")!;
        var options = new FingerprintOptions { IgnoreAnnotations = true };

        var fp1 = SchemaFingerprinter.Compute(schema1, options);
        var fp2 = SchemaFingerprinter.Compute(schema2, options);

        Assert.Equal(fp1, fp2);
    }

    [Fact]
    public void Compute_IncludesAnnotations_WhenConfigured()
    {
        var schema1 = JsonNode.Parse("""{"type": "string", "description": "A string value"}""")!;
        var schema2 = JsonNode.Parse("""{"type": "string", "description": "Different description"}""")!;
        var options = new FingerprintOptions { IgnoreAnnotations = false };

        var fp1 = SchemaFingerprinter.Compute(schema1, options);
        var fp2 = SchemaFingerprinter.Compute(schema2, options);

        Assert.NotEqual(fp1, fp2);
    }

    [Fact]
    public void Compute_IncludesRequiredSet_WhenConfigured()
    {
        var schema1 = JsonNode.Parse("""{"type": "object", "required": ["name", "age"]}""")!;
        var schema2 = JsonNode.Parse("""{"type": "object", "required": ["age", "name"]}""")!;
        var options = new FingerprintOptions { IncludeRequiredSet = true };

        var fp1 = SchemaFingerprinter.Compute(schema1, options);
        var fp2 = SchemaFingerprinter.Compute(schema2, options);

        // Required set is sorted, so order doesn't matter
        Assert.Equal(fp1, fp2);
    }

    [Fact]
    public void Compute_DifferentRequired_DifferentFingerprint()
    {
        var schema1 = JsonNode.Parse("""{"type": "object", "required": ["name"]}""")!;
        var schema2 = JsonNode.Parse("""{"type": "object", "required": ["age"]}""")!;
        var options = new FingerprintOptions { IncludeRequiredSet = true };

        var fp1 = SchemaFingerprinter.Compute(schema1, options);
        var fp2 = SchemaFingerprinter.Compute(schema2, options);

        Assert.NotEqual(fp1, fp2);
    }

    [Fact]
    public void Compute_ProducesBase64EncodedSha256()
    {
        var schema = JsonNode.Parse("""{"type": "string"}""")!;
        var options = new FingerprintOptions();

        var fingerprint = SchemaFingerprinter.Compute(schema, options);

        // SHA-256 produces 32 bytes, which Base64 encodes to 44 characters
        Assert.Equal(44, fingerprint.Length);
        Assert.EndsWith("=", fingerprint); // Base64 padding
    }

    [Fact]
    public void Compute_HandlesNestedSchemas()
    {
        var schema = JsonNode.Parse("""
        {
            "type": "object",
            "properties": {
                "user": {
                    "type": "object",
                    "properties": {
                        "name": {"type": "string"}
                    }
                }
            }
        }
        """)!;
        var options = new FingerprintOptions();

        var fingerprint = SchemaFingerprinter.Compute(schema, options);

        Assert.NotNull(fingerprint);
        Assert.Equal(44, fingerprint.Length);
    }

    [Fact]
    public void Compute_HandlesArrays()
    {
        var schema = JsonNode.Parse("""
        {
            "type": "array",
            "items": {"type": "string"}
        }
        """)!;
        var options = new FingerprintOptions();

        var fingerprint = SchemaFingerprinter.Compute(schema, options);

        Assert.NotNull(fingerprint);
        Assert.Equal(44, fingerprint.Length);
    }
}
