namespace LedStarDemo;

/// <summary>
/// Effect: Running Stars (Бегущие Звёзды)
/// Последовательно подсвечивает группы LED, создавая эффект бегущей волны.
/// </summary>
sealed class EffectRunningStars : EffectArrays, IEffect
{
    public string Name => "Running Stars";
    public int DefaultFrames => 5;
    public short FrameDelayMs => 200;
    static readonly int[][] Stars =
    [
        [3, 7, 11, 15, 19],
        [4, 8, 12, 16, 20],
        [5, 9, 13, 17, 1],
        [6, 10, 14, 18, 2],
    ];

    public List<byte[]> Generate(int count)
    {
        return Generate(count, Stars, new LedColor { R = 0xFF, G = 0x00, B = 0x00 },
                                  new[]
                                  {
                                    new LedColor { R = 0xFF, G = 0xFF, B = 0x00 },
                                    new LedColor { R = 0xFF, G = 0x00, B = 0xFF },
                                    new LedColor { R = 0xFF, G = 0xFF, B = 0x00 },
                                  }
                                  );
    }
}
