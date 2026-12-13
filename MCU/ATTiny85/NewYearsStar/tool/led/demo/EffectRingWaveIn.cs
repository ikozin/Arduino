namespace LedStarDemo;

/// <summary>
/// Ring Wave In (Кольцевая Волна — Внутрь)
/// Цветовая волна распространяется от краёв к центру.
/// </summary>
sealed class EffectRingWaveIn : EffectArrays, IEffect
{
    public string Name => "Ring Wave In";
    public int DefaultFrames => 1;
    public short FrameDelayMs => 300;
    static readonly int[][] Rings =
    [
        [3, 7, 11, 15, 19],
        [2, 4, 6, 8, 10, 12, 14, 16, 18, 20],
        [1, 5, 9, 13, 17],
        [0],
    ];

    public List<byte[]> Generate(int count)
    {
        LedColor back = new LedColor() { R = 0xFF, G = 0x00, B = 0x00 };
        LedColor front = new LedColor() { R = 0xFF, G = 0x00, B = 0xFF };
        return Generate(count, Rings, back, front);
    }
}
