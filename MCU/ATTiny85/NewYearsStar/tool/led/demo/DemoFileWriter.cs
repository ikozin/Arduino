using System.Buffers.Binary;

namespace LedStarDemo;

/// <summary>
/// Запись демо-файла в бинарный формат LED-звезды.
/// Формат: [typeByte][timeLE2][R0G0B0 ... R20G20B20] ... [0xFF]
/// </summary>
static class DemoFileWriter
{
    /// <summary>
    /// Записывает кадры в бинарный файл demo.bin.
    /// </summary>
    /// <param name="frames">Список кадров (каждый — 63 байта R,G,B на LED).</param>
    /// <param name="outputPath">Путь выходного файла.</param>
    /// <param name="frameDurationMs">Длительность каждого кадра в мс.</param>
    public static void Write(List<byte[]> frames, string outputPath, short frameDurationMs = 100)
    {
        using var fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write);
        using var bw = new BinaryWriter(fs);

        foreach (var colors in frames)
        {
            bw.Write(Program.FullArrayWithType);
            bw.Write(frameDurationMs);
            bw.Write(colors);
        }
        bw.Write(Program.EndMarker);

        Console.WriteLine($"demo.bin written: {frames.Count} frames -> {fs.Length} bytes");
        Console.WriteLine($"Output: {outputPath}");
    }
}
