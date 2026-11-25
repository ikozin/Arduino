using LedStarSimulator.Models;
using LedStarSimulator.ViewModels;
using Xunit;

namespace LedStarSimulator.Tests;

/// <summary>
/// Тесты для SequenceItemFactory.
/// </summary>
public class SequenceItemFactoryTests
{
    [Theory]
    [InlineData(0, typeof(SingleColorItem))]
    [InlineData(1, typeof(ColorWithIndicesItem))]
    [InlineData(2, typeof(FullArrayItem))]
    [InlineData(3, typeof(BackgroundWithIndicesItem))]
    public void FromTypeCode_ReturnsCorrectType(byte typeCode, Type expectedType)
    {
        // Act
        var item = SequenceItemFactory.FromTypeCode(typeCode, 0);

        // Assert
        Assert.IsType(expectedType, item);
    }

    [Theory]
    [InlineData(0, SequenceItemType.SingleColor)]
    [InlineData(1, SequenceItemType.ColorWithIndices)]
    [InlineData(2, SequenceItemType.FullArray)]
    [InlineData(3, SequenceItemType.BackgroundWithIndices)]
    public void FromTypeCode_SetsCorrectTypeProperty(byte typeCode, SequenceItemType expectedType)
    {
        // Act
        var item = SequenceItemFactory.FromTypeCode(typeCode, 0);

        // Assert
        Assert.Equal(expectedType, item.Type);
    }

    [Theory]
    [InlineData(0, 500)]
    [InlineData(1, 1000)]
    [InlineData(2, 250)]
    [InlineData(3, 750)]
    public void FromTypeCode_SetsTimeCorrectly(byte typeCode, short time)
    {
        // Act
        var item = SequenceItemFactory.FromTypeCode(typeCode, time);

        // Assert
        Assert.Equal(time, item.Time);
    }

    [Fact]
    public void FromTypeCode_InvalidTypeCode_ThrowsException()
    {
        // Act & Assert
        var ex = Assert.Throws<InvalidOperationException>(() => SequenceItemFactory.FromTypeCode(5, 0));
        Assert.Contains("Неизвестный тип данных", ex.Message);
    }
}
