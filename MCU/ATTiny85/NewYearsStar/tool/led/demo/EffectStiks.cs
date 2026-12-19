namespace LedStarDemo;

/// <summary>
/// Effect: Stiks (Стики)
/// Последовательно подсвечивает группы из 3 смежных LED, остальные — фоновый цвет.
/// </summary>
sealed class EffectStiks : EffectArrays, IEffect
{
    public string Name => "Stiks";
    public int DefaultFrames => 1;
    public short FrameDelayMs => 200;
    static readonly int[][] Stiks =
    [
        [1, 2, 3],
        [3, 4, 5],
        [5, 6, 7],
        [7, 8, 9],
        [9, 10, 11],
        [11, 12, 13],
        [13, 14, 15],
        [15, 16, 17],
        [17, 18, 19],
        [19, 20, 1],
    ];

    public List<byte[]> Generate(int count)
    {
        return Generate(count, Stiks, new LedColor { R = 0xFF, G = 0x00, B = 0x00 },
                                new LedColor { R = 0xFF, G = 0x00, B = 0xFF });
    }
}
