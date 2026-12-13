namespace LedStarDemo;

/// <summary>
/// Color Shimmer (Переливание Цветов)
/// Плавное непрерывное переливание цветов по всем LED.
/// Каждый LED проходит полный спектр оттенков со сдвигом фазы,
/// создавая эффект переливающейся радуги.
/// </summary>
sealed class EffectColorShimmer : IEffect
{
    public string Name => "Color Shimmer";
    public int DefaultFrames => 60;
    public short FrameDelayMs => 100;
    public List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[Program.LedCount * 3];

        for (int f = 0; f < count; f++)
        {
            float t = f / (float)count;
            float globalHue = t % 1f;

            for (int i = 0; i < Program.LedCount; i++)
            {
                float hue = (globalHue + i * 0.048f) % 1f;

                float sat = 0.85f + 0.15f * (float)Math.Sin(t * Math.PI * 2f + i * 0.5f);
                float lit = 0.45f + 0.15f * (float)Math.Sin(t * Math.PI * 4f + i * 0.3f);

                var (r, g, b) = Program.HslToRgb(hue, sat, lit);

                if (i == 0)
                {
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
