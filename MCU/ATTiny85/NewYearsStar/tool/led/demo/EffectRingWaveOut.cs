namespace LedStarDemo;

/// <summary>
/// Effect: Ring Wave Out (Кольцевая Волна — Наружу)
/// Цветовая волна распространяется от центра к краям по кольцам светодиодов.
///
/// Структура колец:
///   Кольцо 0: [0]                    — 1  LED (центр)
///   Кольцо 1: [1, 5, 9, 13, 17]     — 5  LED
///   Кольцо 2: [2, 4, 6, 8, 10, 12, 14, 16, 18, 20] — 10 LED
///   Кольцо 3: [3, 7, 11, 15, 19]    — 5  LED
/// </summary>
sealed class EffectRingWaveOut : EffectArrays, IEffect
{
    public string Name => "Ring Wave Out";
    public int DefaultFrames => 1;
    public short FrameDelayMs => 200;
    static readonly int[][] Rings =
    [
        [0],
        [1, 5, 9, 13, 17],
        [2, 4, 6, 8, 10, 12, 14, 16, 18, 20],
        [3, 7, 11, 15, 19],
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
