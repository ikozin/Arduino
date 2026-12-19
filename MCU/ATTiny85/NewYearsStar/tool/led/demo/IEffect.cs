namespace LedStarDemo;

/// <summary>
/// Интерфейс для демо-эффектов LED-звезды.
/// </summary>
interface IEffect
{
    /// <summary>Человекочитаемое название эффекта.</summary>
    string Name { get; }

    /// <summary>Количество кадров по умолчанию.</summary>
    int DefaultFrames { get; }

    short FrameDelayMs { get; }

    /// <summary>Генерирует кадры эффекта.</summary>
    List<byte[]> Generate(int count);
}
