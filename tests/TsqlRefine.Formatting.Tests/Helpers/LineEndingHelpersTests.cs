using TsqlRefine.Formatting.Helpers.Whitespace;
using Xunit;

namespace TsqlRefine.Formatting.Tests.Helpers;

public sealed class LineEndingHelpersTests
{
    #region DetectLineEnding

    [Fact]
    public void DetectLineEnding_Crlf_ReturnsCrlf()
    {
        var input = "line1\r\nline2\r\nline3";
        var result = LineEndingHelpers.DetectLineEnding(input);
        Assert.Equal("\r\n", result);
    }

    [Fact]
    public void DetectLineEnding_Lf_ReturnsLf()
    {
        var input = "line1\nline2\nline3";
        var result = LineEndingHelpers.DetectLineEnding(input);
        Assert.Equal("\n", result);
    }

    [Fact]
    public void DetectLineEnding_MixedCrlfAndLf_CrlfTakesPrecedence()
    {
        // CRLF takes precedence even when mixed with LF
        var input = "line1\r\nline2\nline3";
        var result = LineEndingHelpers.DetectLineEnding(input);
        Assert.Equal("\r\n", result);
    }

    [Fact]
    public void DetectLineEnding_NoLineEndings_ReturnsDefault()
    {
        var input = "single line without newline";
        var result = LineEndingHelpers.DetectLineEnding(input);
        Assert.Equal("\n", result); // default
    }

    [Fact]
    public void DetectLineEnding_NoLineEndings_ReturnsCustomDefault()
    {
        var input = "single line";
        var result = LineEndingHelpers.DetectLineEnding(input, "\r\n");
        Assert.Equal("\r\n", result);
    }

    [Fact]
    public void DetectLineEnding_EmptyString_ReturnsDefault()
    {
        var result = LineEndingHelpers.DetectLineEnding("");
        Assert.Equal("\n", result);
    }

    [Fact]
    public void DetectLineEnding_OnlyCrlf_ReturnsCrlf()
    {
        var input = "\r\n";
        var result = LineEndingHelpers.DetectLineEnding(input);
        Assert.Equal("\r\n", result);
    }

    [Fact]
    public void DetectLineEnding_OnlyLf_ReturnsLf()
    {
        var input = "\n";
        var result = LineEndingHelpers.DetectLineEnding(input);
        Assert.Equal("\n", result);
    }

    #endregion

    #region SplitByLineEnding

    [Fact]
    public void SplitByLineEnding_Crlf_SplitsCorrectly()
    {
        var input = "line1\r\nline2\r\nline3";
        var result = LineEndingHelpers.SplitByLineEnding(input, "\r\n");
        Assert.Equal(["line1", "line2", "line3"], result);
    }

    [Fact]
    public void SplitByLineEnding_Lf_SplitsCorrectly()
    {
        var input = "line1\nline2\nline3";
        var result = LineEndingHelpers.SplitByLineEnding(input, "\n");
        Assert.Equal(["line1", "line2", "line3"], result);
    }

    [Fact]
    public void SplitByLineEnding_EmptyString_ReturnsSingleEmptyElement()
    {
        var result = LineEndingHelpers.SplitByLineEnding("", "\n");
        Assert.Single(result);
        Assert.Equal("", result[0]);
    }

    [Fact]
    public void SplitByLineEnding_NoLineEndings_ReturnsSingleElement()
    {
        var input = "single line";
        var result = LineEndingHelpers.SplitByLineEnding(input, "\n");
        Assert.Single(result);
        Assert.Equal("single line", result[0]);
    }

    [Fact]
    public void SplitByLineEnding_TrailingLineEnding_IncludesEmptyLastElement()
    {
        var input = "line1\nline2\n";
        var result = LineEndingHelpers.SplitByLineEnding(input, "\n");
        Assert.Equal(["line1", "line2", ""], result);
    }

    [Fact]
    public void SplitByLineEnding_MultipleConsecutiveLineEndings_PreservesEmptyLines()
    {
        var input = "line1\n\n\nline4";
        var result = LineEndingHelpers.SplitByLineEnding(input, "\n");
        Assert.Equal(["line1", "", "", "line4"], result);
    }

    [Fact]
    public void SplitByLineEnding_Crlf_PreservesEmptyLines()
    {
        var input = "line1\r\n\r\nline3";
        var result = LineEndingHelpers.SplitByLineEnding(input, "\r\n");
        Assert.Equal(["line1", "", "line3"], result);
    }

    #endregion

    #region TransformLines

    [Fact]
    public void TransformLines_Lf_PreservesLineEndingAndTransformsEachLine()
    {
        var input = "line1\nline2";
        var result = LineEndingHelpers.TransformLines(input, (line, _) => $"[{line}]");
        Assert.Equal("[line1]\n[line2]", result);
    }

    [Fact]
    public void TransformLines_Crlf_PreservesLineEndingAndPassesLineIndex()
    {
        var input = "line1\r\nline2\r\nline3";
        var result = LineEndingHelpers.TransformLines(input, (line, index) => $"{index}:{line}");
        Assert.Equal("0:line1\r\n1:line2\r\n2:line3", result);
    }

    [Fact]
    public void TransformLines_NullTransformer_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            LineEndingHelpers.TransformLines("line1", transformLine: null!));
    }

    #endregion

    #region NormalizeStandaloneCr

    [Fact]
    public void NormalizeStandaloneCr_NullInput_ReturnsNull()
    {
        Assert.Null(LineEndingHelpers.NormalizeStandaloneCr(null!));
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("SELECT id", "SELECT id")]
    [InlineData("SELECT id\r\nFROM users", "SELECT id\r\nFROM users")]
    [InlineData("SELECT id\rFROM users", "SELECT id\nFROM users")]
    [InlineData("SELECT\rid\rFROM\rusers", "SELECT\nid\nFROM\nusers")]
    [InlineData("SELECT id\r\nFROM users\rWHERE 1=1", "SELECT id\r\nFROM users\nWHERE 1=1")]
    [InlineData("SELECT id\r", "SELECT id\n")]
    [InlineData("SELECT\r\rid", "SELECT\n\nid")]
    [InlineData("SELECT\r\r\nFROM", "SELECT\n\r\nFROM")]
    [InlineData("SELECT 'a\rb'", "SELECT 'a\rb'")]
    [InlineData("SELECT [a\rb]", "SELECT [a\rb]")]
    [InlineData("SELECT 1 /* a\rb */", "SELECT 1 /* a\rb */")]
    [InlineData("SELECT 1 -- a\rb", "SELECT 1 -- a\nb")]
    [InlineData("-- a\r\nSELECT 1", "-- a\r\nSELECT 1")]
    public void NormalizeStandaloneCr_OnlyNormalizesUnprotectedLineBreaks(string input, string expected)
    {
        Assert.Equal(expected, LineEndingHelpers.NormalizeStandaloneCr(input));
    }

    #endregion
}
