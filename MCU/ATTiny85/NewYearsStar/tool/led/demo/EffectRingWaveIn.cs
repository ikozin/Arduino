namespace LedStarDemo;

/// <summary>
/// Ring Wave In (Кольцевая Волна — Внутрь)
/// Цветовая волна распространяется от краёв к центру.
/// </summary>
sealed class EffectRingWaveIn : EffectArrays, IEffect
{
    public string Name => "Ring Wave In";
    public int DefaultFrames => 1;
    public short FrameDelayMs => 200;
    static readonly int[][] Rings =
    [
        [3, 7, 11, 15, 19],
        [2, 4, 6, 8, 10, 12, 14, 16, 18, 20],
        [1, 5, 9, 13, 17],
        [0],
    ];

    public List<byte[]> Generate(int count)
    {
        return Generate(count, Rings, new LedColor { R = 0xFF, G = 0x00, B = 0x00 },
                                  new[]
                                  {
                                    new LedColor { R = 0xFF, G = 0xFF, B = 0x00 },
                                    new LedColor { R = 0xFF, G = 0x00, B = 0xFF },
                                    new LedColor { R = 0xFF, G = 0xFF, B = 0x00 },
                                  }
                                  );
    }
}
