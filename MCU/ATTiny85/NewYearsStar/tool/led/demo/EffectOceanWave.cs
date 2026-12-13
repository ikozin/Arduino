namespace LedStarDemo;

/// <summary>
/// Ocean Wave (Океанская Волна)
/// Плавная сине-голубая волна по контуру звезды.
/// </summary>
sealed class EffectOceanWave : IEffect
{
    public string Name => "Ocean Wave";
    public int DefaultFrames => 40;
    public short FrameDelayMs => 100;
    public List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[Program.LedCount * 3];

        for (int f = 0; f < count; f++)
        {
            float t = f * 0.1f;

            for (int i = 0; i < Program.LedCount; i++)
            {
                float wave1 = (float)Math.Sin(t + i * 0.6f);
                float wave2 = (float)Math.Sin(t * 1.5f + i * 0.4f);
                float combined = (wave1 + wave2) * 0.5f;

                float hue = 0.5f + combined * 0.08f;
                float sat = 0.8f + 0.2f * Math.Max(0f, combined);
                float lit = 0.25f + 0.35f * Math.Max(0f, combined);

                var (r, g, b) = Program.HslToRgb(hue % 1f, sat, Math.Clamp(lit, 0f, 1f));

                if (i == 0)
                {
                    float centerWave = 0.5f + 0.5f * (float)Math.Sin(t * 0.7f);
                    Program.SetLed(colors, 0,
                        (byte)(30 * centerWave),
                        (byte)(160 * centerWave),
                        (byte)(200 * centerWave));
                }

                Program.SetLed(colors, i, r, g, b);
            }

            result.Add(colors.ToArray());
        }
        return result;
    }
}
