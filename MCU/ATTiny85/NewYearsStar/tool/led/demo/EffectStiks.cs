namespace LedStarDemo;

/// <summary>
/// Effect: Stiks (Стики)
/// Последовательно подсвечивает группы из 3 смежных LED, остальные — фоновый цвет.
/// </summary>
sealed class EffectStiks : IEffect
{
    public string Name => "Stiks";
    public int DefaultFrames => 1;

    // Группы из 3 смежных LED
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
        var result = new List<byte[]>(count * Stiks.Length);
        byte[] colors = new byte[Program.LedCount * 3];

        const byte backR = 0xFF, backG = 0x00, backB = 0x00;
        const byte frontR = 0xFF, frontG = 0x00, frontB = 0xFF;

        for (int n = 0; n < count; n++)
        {
            foreach (int[] stik in Stiks)
            {
                SetBackground(colors, backR, backG, backB);
                SetGroup(colors, stik, frontR, frontG, frontB);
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

    /// <summary>Устанавливает цвет группы LED.</summary>
    static void SetGroup(byte[] colors, int[] group, byte r, byte g, byte b)
    {
        for (int i = 0; i < group.Length; i++)
        {
            Program.SetLed(colors, group[i], r, g, b);
        }
    }
}
