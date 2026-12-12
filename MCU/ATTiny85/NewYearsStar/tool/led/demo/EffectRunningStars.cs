namespace LedStarDemo;

/// <summary>
/// Effect: Running Stars (Бегущие Звёзды)
/// Последовательно подсвечивает группы LED, создавая эффект бегущей волны.
/// </summary>
sealed class EffectRunningStars : IEffect
{
    public string Name => "Running Stars";
    public int DefaultFrames => 5;

    // Группы LED для эффекта бегущей волны
    static readonly int[][] Stars =
    [
        [3, 7, 11, 15, 19],
        [4, 8, 12, 16, 20],
        [5, 9, 13, 17, 1],
        [6, 10, 14, 18, 2],
    ];

    public List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>(count * Stars.Length);
        byte[] colors = new byte[Program.LedCount * 3];

        const byte backR = 0xFF, backG = 0x00, backB = 0x00;
        const byte frontR = 0xFF, frontG = 0x00, frontB = 0xFF;

        for (int n = 0; n < count; n++)
        {
            foreach (int[] star in Stars)
            {
                SetBackground(colors, backR, backG, backB);
                SetGroup(colors, star, frontR, frontG, frontB);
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
