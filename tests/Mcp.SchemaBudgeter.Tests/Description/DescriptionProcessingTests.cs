using Mcp.SchemaBudgeter.Description;

namespace Mcp.SchemaBudgeter.Tests.Description;

public class WhitespaceNormalizerTests
{
    [Fact]
    public void Normalize_CollapsesMultipleSpaces()
    {
        var input = "Hello    world";
        var result = WhitespaceNormalizer.Normalize(input);
        Assert.Equal("Hello world", result);
    }

    [Fact]
    public void Normalize_ConvertsNewlinesToSpaces()
    {
        var input = "Hello\nworld";
        var result = WhitespaceNormalizer.Normalize(input);
        Assert.Equal("Hello world", result);
    }

    [Fact]
    public void Normalize_TrimsLeadingAndTrailing()
    {
        var input = "  Hello world  ";
        var result = WhitespaceNormalizer.Normalize(input);
        Assert.Equal("Hello world", result);
    }

    [Fact]
    public void Normalize_HandlesTabsAndCarriageReturns()
    {
        var input = "Hello\t\r\nworld";
        var result = WhitespaceNormalizer.Normalize(input);
        Assert.Equal("Hello world", result);
    }

    [Fact]
    public void Normalize_ReturnsEmpty_ForWhitespaceOnly()
    {
        var input = "   \n\t  ";
        var result = WhitespaceNormalizer.Normalize(input);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void Normalize_PreservesUnicode()
    {
        var input = "Hello  世界  test";
        var result = WhitespaceNormalizer.Normalize(input);
        Assert.Equal("Hello 世界 test", result);
    }
}

public class SentenceExtractorTests
{
    [Fact]
    public void ExtractFirst_ExtractsFirstSentence()
    {
        var input = "This is the first sentence. This is the second.";
        var result = SentenceExtractor.ExtractFirst(input, 200);
        Assert.Equal("This is the first sentence.", result);
    }

    [Fact]
    public void ExtractFirst_HandlesQuestionMark()
    {
        var input = "What is this? Something else.";
        var result = SentenceExtractor.ExtractFirst(input, 200);
        Assert.Equal("What is this?", result);
    }

    [Fact]
    public void ExtractFirst_HandlesExclamationMark()
    {
        var input = "Hello world! More text.";
        var result = SentenceExtractor.ExtractFirst(input, 200);
        Assert.Equal("Hello world!", result);
    }

    [Fact]
    public void ExtractFirst_TruncatesLongSentence()
    {
        var input = "This is a very long sentence that exceeds the maximum character limit we want to allow.";
        var result = SentenceExtractor.ExtractFirst(input, 30);
        Assert.True(result.Length <= 30);
    }

    [Fact]
    public void ExtractFirst_FallsBackToTruncation_WhenNoTerminator()
    {
        var input = "No sentence terminator here";
        var result = SentenceExtractor.ExtractFirst(input, 15);
        Assert.True(result.Length <= 15);
    }

    [Fact]
    public void ExtractFirst_ReturnsEmpty_ForEmptyInput()
    {
        var result = SentenceExtractor.ExtractFirst("", 100);
        Assert.Equal(string.Empty, result);
    }
}

public class WordBoundaryTruncatorTests
{
    [Fact]
    public void Truncate_TruncatesAtWordBoundary()
    {
        var input = "Hello beautiful world";
        var result = WordBoundaryTruncator.Truncate(input, 15);
        Assert.Equal("Hello beautiful", result);
    }

    [Fact]
    public void Truncate_DoesNotTruncate_WhenUnderLimit()
    {
        var input = "Short text";
        var result = WordBoundaryTruncator.Truncate(input, 100);
        Assert.Equal("Short text", result);
    }

    [Fact]
    public void Truncate_AddsEllipsis_WhenProvided()
    {
        var input = "Hello beautiful world";
        var result = WordBoundaryTruncator.Truncate(input, 18, "...");
        Assert.True(result.EndsWith("..."));
        Assert.True(result.Length <= 18);
    }

    [Fact]
    public void Truncate_HandlesNoSpaces()
    {
        var input = "Superlongwordwithoutspaces";
        var result = WordBoundaryTruncator.Truncate(input, 10);
        Assert.True(result.Length <= 10);
    }

    [Fact]
    public void Truncate_ReturnsEmpty_ForEmptyInput()
    {
        var result = WordBoundaryTruncator.Truncate("", 100);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void Truncate_PreservesUnicode()
    {
        var input = "Hello 世界 test";
        var result = WordBoundaryTruncator.Truncate(input, 100);
        Assert.Equal("Hello 世界 test", result);
    }
}
