namespace LedStarDemo;

/// <summary>
/// Effect 15: Color Shimmer (Переливание Цветов)
/// Smooth, continuous color shimmer across all LEDs.
/// Each LED cycles through the full hue spectrum with a phase offset,
/// creating a flowing iridescent rainbow effect.
/// </summary>
static class EffectColorShimmer
{
    public static List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[Program.LedCount * 3];

        for (int f = 0; f < count; f++)
        {
            float t = f / (float)count;
            float globalHue = t % 1f; // full spectrum over the animation

            for (int i = 0; i < Program.LedCount; i++)
            {
                // Phase offset per LED creates the flowing wave
                float hue = (globalHue + i * 0.048f) % 1f;

                // Saturation and lightness for iridescent feel
                float sat = 0.85f + 0.15f * (float)Math.Sin(t * Math.PI * 2f + i * 0.5f);
                float lit = 0.45f + 0.15f * (float)Math.Sin(t * Math.PI * 4f + i * 0.3f);

                var (r, g, b) = Program.HslToRgb(hue, sat, lit);

                if (i == 0)
                {
                    // Center: brighter, white-leaning
                    float centerBright = 0.7f + 0.3f * (float)Math.Sin(t * Math.PI * 2f);
                    Program.SetLed(colors, 0,
                        (byte)(255 * centerBright),
                        (byte)(255 * centerBright),
                        (byte)(255 * centerBright));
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
