namespace LedStarDemo;

/// <summary>
/// Shooting Star (Падающая Звезда)
/// Яркий «кометный» след проносится по точкам звезды.
/// </summary>
sealed class EffectShootingStar : IEffect
{
    public string Name => "Shooting Star";
    public int DefaultFrames => 30;
    public short FrameDelayMs => 200;
    public List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[Program.LedCount * 3];

        for (int f = 0; f < count; f++)
        {
            Array.Fill(colors, (byte)0);

            float pos = f * 20f / count;
            int headIdx = (int)pos % 20 + 1;
            float frac = pos - (int)pos;

            Program.SetLed(colors, headIdx, 255, 255, 240);

            for (int t = 1; t <= 3; t++)
            {
                int trailIdx = ((headIdx - 1 - t) % 20 + 20) % 20 + 1;
                float intensity = (1f - t / 4f) * (1f - frac);
                if (intensity > 0)
                {
                    Program.SetLed(colors, trailIdx,
                        (byte)(255 * intensity),
                        (byte)(180 * intensity),
                        (byte)(80 * intensity));
                }
            }

            Program.SetLed(colors, 0, 40, 40, 50);

            result.Add(colors.ToArray());
        }
        return result;
    }
}
