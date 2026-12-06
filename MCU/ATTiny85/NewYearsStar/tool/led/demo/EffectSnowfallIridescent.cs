namespace LedStarDemo;

/// <summary>
/// Effect 10: Snowfall Iridescent (Переливающийся Снег)
/// Falling "snowflakes" with iridescent color shifts on each LED.
/// </summary>
static class EffectSnowfallIridescent
{
    public static List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[Program.LedCount * 3];
        var rand = new Random(77);

        // Per-LED iridescent base hue offset
        var iriHue = new float[Program.LedCount];
        for (int i = 0; i < Program.LedCount; i++)
            iriHue[i] = rand.NextSingle();

        for (int f = 0; f < count; f++)
        {
            float t = f * 0.03f;

            for (int i = 0; i < Program.LedCount; i++)
            {
                float shimmer = 0.5f + 0.5f * (float)Math.Sin(t * 3f + i * 1.7f);
                float sparkle = (float)Math.Pow(shimmer, 3f); // sharper peaks

                float hue = (iriHue[i] + t * 0.2f) % 1f;
                var (r, g, b) = Program.HslToRgb(hue, 0.6f + 0.4f * sparkle, 0.2f + 0.6f * sparkle);

                if (i == 0)
                {
                    // Center: soft white-silver
                    float centerBright = 0.5f + 0.5f * (float)Math.Sin(t * 2f);
                    Program.SetLed(colors, 0,
                        (byte)(180 * centerBright),
                        (byte)(190 * centerBright),
                        (byte)(220 * centerBright));
                }
                else
                {
                    Program.SetLed(colors, i, r, g, b);
                }
            }

            result.Add(colors.ToArray());
        }
        return result;
    }
}
