using LedStarSimulator.ViewModels;
using Xunit;

namespace LedStarSimulator.Tests;

/// <summary>
/// Тесты для HexValidator.
/// </summary>
public class HexValidatorTests
{
    [Theory]
    [InlineData("#FF0000", true)]
    [InlineData("FF0000", true)]
    [InlineData("#abcdef", true)]
    [InlineData("#ABCDEF", true)]
    [InlineData("#GHIJKL", false)]
    [InlineData("GGGGGG", false)]
    [InlineData("#FF00", true)]
    [InlineData("#FF000", true)]
    [InlineData("#FF00000", false)]
    [InlineData("", true)]
    [InlineData(" ", true)]
    public void IsValid_ReturnsCorrectResult(string text, bool expected)
    {
        // Act
        var result = HexValidator.IsValid(text);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("#FF", 'A', true)]
    [InlineData("#FF0000", 'A', false)]
    [InlineData("#FF000", 'G', false)]
    [InlineData("#FF000", 'A', true)]
    [InlineData("", 'F', true)]
    public void CanAcceptInput_ReturnsCorrectResult(string currentText, char newChar, bool expected)
    {
        // Act
        var result = HexValidator.CanAcceptInput(currentText, newChar);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("#FF0000", "FF0000")]
    [InlineData("FF0000", "FF0000")]
    [InlineData("#abcdef", "abcdef")]
    [InlineData("abcdef", "abcdef")]
    [InlineData("#FF", "")]
    [InlineData("", "")]
    [InlineData("invalid", "")]
    public void ExtractHex_ReturnsCorrectValue(string text, string expected)
    {
        // Act
        var result = HexValidator.ExtractHex(text);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(255, 0, 0, "#FF0000")]
    [InlineData(0, 255, 0, "#00FF00")]
    [InlineData(0, 0, 255, "#0000FF")]
    [InlineData(16, 32, 48, "#102030")]
    [InlineData(0, 0, 0, "#000000")]
    [InlineData(255, 255, 255, "#FFFFFF")]
    public void FormatHex_ReturnsCorrectFormat(byte r, byte g, byte b, string expected)
    {
        // Act
        var result = HexValidator.FormatHex(r, g, b);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData('0', true)]
    [InlineData('9', true)]
    [InlineData('A', true)]
    [InlineData('F', true)]
    [InlineData('a', true)]
    [InlineData('f', true)]
    [InlineData('G', false)]
    [InlineData('z', false)]
    [InlineData(' ', false)]
    public void IsAsciiHexDigit_ReturnsCorrectResult(char c, bool expected)
    {
        // Act
        var result = HexValidator.IsAsciiHexDigit(c);

        // Assert
        Assert.Equal(expected, result);
    }
}
