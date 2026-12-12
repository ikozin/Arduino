namespace LedStarDemo;

/// <summary>
/// Effect 16: Ring Wave Out (Кольцевая Волна — Наружу)
/// Цветовая волна распространяется от центра к краям по кольцам светодиодов.
/// Каждый кадр подсвечивает одно кольцо, остальные — фоновый цвет.
///
/// Структура колец:
///   Кольцо 0: [0]                    — 1  LED (центр)
///   Кольцо 1: [1, 5, 9, 13, 17]     — 5  LED
///   Кольцо 2: [2, 4, 6, 8, 10, 12, 14, 16, 18, 20] — 10 LED
///   Кольцо 3: [3, 7, 11, 15, 19]    — 5  LED
/// </summary>
sealed class EffectRingWaveOut : IEffect
{
    public string Name => "Ring Wave Out";
    public int DefaultFrames => 1;

    // Индексы светодиодов по кольцам (от центра к краям)
    static readonly int[][] Rings =
    [
        [0],                                                // 1
        [1, 5, 9, 13, 17],                                  // 5
        [2, 4, 6, 8, 10, 12, 14, 16, 18, 20],              // 10
        [3, 7, 11, 15, 19],                                 // 5
    ];

    public List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>(count * Rings.Length);
        byte[] colors = new byte[Program.LedCount * 3];

        const byte backR = 0xFF, backG = 0x00, backB = 0x00;
        const byte frontR = 0xFF, frontG = 0x00, frontB = 0xFF;

        for (int n = 0; n < count; n++)
        {
            foreach (int[] ring in Rings)
            {
                SetBackground(colors, backR, backG, backB);
                SetRing(colors, ring, frontR, frontG, frontB);
                result.Add(colors.ToArray());
            }
        }
        return result;
    }

    /// <summary>Заполняет буфер фоновым цветом.</summary>
    static void SetBackground(byte[] colors, byte r, byte g, byte b)
    {
        for (int i = 0; i < colors.Length; i += 3)
        {
            colors[i] = r;
            colors[i + 1] = g;
            colors[i + 2] = b;
        }
    }

    /// <summary>Устанавливает цвет светодиодов указанного кольца.</summary>
    static void SetRing(byte[] colors, int[] ring, byte r, byte g, byte b)
    {
        for (int i = 0; i < ring.Length; i++)
        {
            Program.SetLed(colors, ring[i], r, g, b);
        }
    }
}
