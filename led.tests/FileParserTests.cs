using System.IO;
using LedStarSimulator.Models;
using LedStarSimulator.ViewModels;
using Xunit;

namespace LedStarSimulator.Tests;

/// <summary>
/// Тесты для FileParser: парсинг всех 4 типов данных.
/// Формат: typeByte (старший бит = флаг времени, младшие 7 бит = код типа),
/// затем опционально 2 байта времени (little-endian), затем данные элемента.
/// </summary>
public class FileParserTests
{
    private readonly string _testDirectory;

    public FileParserTests()
    {
        _testDirectory = Path.Combine(Path.GetTempPath(), "LedStarSimulator.Tests");
        Directory.CreateDirectory(_testDirectory);
    }

    [Fact]
    public void Parse_SingleColor_ReturnsCorrectColors()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "singlecolor.bin");
        // typeByte=0 (тип 0, без времени), R=255, G=128, B=64, then 0xFF
        var bytes = new byte[] { 0x00, 255, 128, 64, 0xFF };
        File.WriteAllBytes(filePath, bytes);

        // Act
        var items = FileParser.Parse(filePath);

        // Assert
        Assert.Single(items);
        var item = Assert.IsType<SingleColorItem>(items[0]);
        Assert.Equal(255, item.Red);
        Assert.Equal(128, item.Green);
        Assert.Equal(64, item.Blue);
        Assert.Equal(SequenceItemType.SingleColor, item.Type);
    }

    [Fact]
    public void Parse_ColorWithIndices_ReturnsCorrectColorsAndIndices()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "colorwithindices.bin");
        // typeByte=1 (тип 1, без времени), R=100, G=150, B=200, IndexCount=3, Indices=[0, 5, 10], then 0xFF
        var bytes = new byte[] { 0x01, 100, 150, 200, 3, 0, 5, 10, 0xFF };
        File.WriteAllBytes(filePath, bytes);

        // Act
        var items = FileParser.Parse(filePath);

        // Assert
        Assert.Single(items);
        var item = Assert.IsType<ColorWithIndicesItem>(items[0]);
        Assert.Equal(100, item.Red);
        Assert.Equal(150, item.Green);
        Assert.Equal(200, item.Blue);
        Assert.Equal(3, item.IndexCount);
        Assert.Equal(3, item.Indices.Length);
        Assert.Equal(0, item.Indices[0]);
        Assert.Equal(5, item.Indices[1]);
        Assert.Equal(10, item.Indices[2]);
    }

    [Fact]
    public void Parse_FullArray_ReturnsCorrectColors()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "fullarray.bin");
        // typeByte=2 (тип 2, без времени), 21 LEDs, each with R=255, G=0, B=0 (red)
        var bytes = new byte[1 + 21 * 3 + 1]; // typeByte + 63 bytes + end marker
        bytes[0] = 0x02; // typeCode=2
        for (int i = 0; i < 21; i++)
        {
            bytes[1 + i * 3] = 255;     // R
            bytes[1 + i * 3 + 1] = 0;   // G
            bytes[1 + i * 3 + 2] = 0;   // B
        }
        bytes[64] = 0xFF; // End marker
        File.WriteAllBytes(filePath, bytes);

        // Act
        var items = FileParser.Parse(filePath);

        // Assert
        Assert.Single(items);
        var item = Assert.IsType<FullArrayItem>(items[0]);
        Assert.Equal(21, item.Colors.Length);
        for (int i = 0; i < 21; i++)
        {
            Assert.Equal(255, item.Colors[i].R);
            Assert.Equal(0, item.Colors[i].G);
            Assert.Equal(0, item.Colors[i].B);
        }
    }

    [Fact]
    public void Parse_BackgroundWithIndices_ReturnsCorrectColorsAndIndices()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "backgroundwithindices.bin");
        // typeByte=3 (тип 3, без времени), BG(R=10, G=20, B=30), LED(R=200, G=150, B=100), IndexCount=2, Indices=[1, 2], then 0xFF
        var bytes = new byte[]
        {
            0x03, // typeCode=3
            10, 20, 30, // Background color
            200, 150, 100, // LED color
            2, // IndexCount
            1, 2, // Indices
            0xFF // End marker
        };
        File.WriteAllBytes(filePath, bytes);

        // Act
        var items = FileParser.Parse(filePath);

        // Assert
        Assert.Single(items);
        var item = Assert.IsType<BackgroundWithIndicesItem>(items[0]);
        Assert.Equal(10, item.BackgroundRed);
        Assert.Equal(20, item.BackgroundGreen);
        Assert.Equal(30, item.BackgroundBlue);
        Assert.Equal(200, item.LedRed);
        Assert.Equal(150, item.LedGreen);
        Assert.Equal(100, item.LedBlue);
        Assert.Equal(2, item.IndexCount);
        Assert.Equal(2, item.Indices.Length);
        Assert.Equal(1, item.Indices[0]);
        Assert.Equal(2, item.Indices[1]);
    }

    [Fact]
    public void Parse_MultipleItems_ReturnsAllItems()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "multiple.bin");
        // SingleColor + ColorWithIndices + end marker (0xFF только в конце)
        var bytes = new byte[]
        {
            0x00, 255, 0, 0, // SingleColor: typeCode=0, R=255, G=0, B=0
            0x01, 0, 255, 0, 1, 0, // ColorWithIndices: typeCode=1, R=0, G=255, B=0, IndexCount=1, Indices=[0]
            0xFF // End marker
        };
        File.WriteAllBytes(filePath, bytes);

        // Act
        var items = FileParser.Parse(filePath);

        // Assert
        Assert.Equal(2, items.Count);
        Assert.IsType<SingleColorItem>(items[0]);
        Assert.IsType<ColorWithIndicesItem>(items[1]);
    }

    [Fact]
    public void Parse_WithTime_ReturnsCorrectTime()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "withtime.bin");
        // SingleColor with time=1000 (0x03E8): hasTime=1, typeCode=0, time=1000
        // bytes: 0x80 (hasTime + typeCode 0), 0xE8, 0x03 (time little-endian), R=255, G=0, B=0, 0xFF
        var bytes = new byte[] { 0x80, 0xE8, 0x03, 255, 0, 0, 0xFF };
        File.WriteAllBytes(filePath, bytes);

        // Act
        var items = FileParser.Parse(filePath);

        // Assert
        Assert.Single(items);
        var item = Assert.IsType<SingleColorItem>(items[0]);
        Assert.Equal(1000, item.Time);
        Assert.Equal(255, item.Red);
    }

    [Fact]
    public void Parse_EmptyFile_ReturnsEmptyCollection()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "empty.bin");
        var bytes = new byte[] { 0xFF };
        File.WriteAllBytes(filePath, bytes);

        // Act
        var items = FileParser.Parse(filePath);

        // Assert
        Assert.Empty(items);
    }

    [Fact]
    public void Parse_TruncatedSingleColor_ThrowsException()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "truncated_singlecolor.bin");
        // typeByte + only R byte, missing G and B
        var bytes = new byte[] { 0x00, 255, 0xFF };
        File.WriteAllBytes(filePath, bytes);

        // Act & Assert
        var ex = Assert.Throws<InvalidOperationException>(() => FileParser.Parse(filePath));
        Assert.Contains("SingleColor", ex.Message);
    }

    [Fact]
    public void Parse_TruncatedColorWithIndices_ThrowsException()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "truncated_colorwithindices.bin");
        // typeByte + color + IndexCount=5 but no index data
        var bytes = new byte[] { 0x01, 255, 0, 0, 5, 0xFF };
        File.WriteAllBytes(filePath, bytes);

        // Act & Assert
        var ex = Assert.Throws<InvalidOperationException>(() => FileParser.Parse(filePath));
        Assert.Contains("индексов", ex.Message);
    }
}
