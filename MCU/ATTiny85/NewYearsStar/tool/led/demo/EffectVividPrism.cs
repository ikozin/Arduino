namespace LedStarDemo;

/// <summary>
/// Vivid Prism (Живая Призма)
/// Яркие насыщенные цвета с плавным переливом по всем LED.
/// Каждый LED имеет свой оттенок, который циклически меняется.
/// </summary>
sealed class EffectVividPrism : IEffect
{
    public string Name => "Vivid Prism";
    public int DefaultFrames => 120;
    public short FrameDelayMs => 100;
    public List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[Program.LedCount * 3];

        for (int f = 0; f < count; f++)
        {
            Array.Fill(colors, (byte)0);

            // Базовая фаза для перелива
            float baseHue = f * (float)(Math.PI * 2 / count) * 3;

            for (int led = 0; led < Program.LedCount; led++)
            {
                // Каждый LED имеет свой сдвиг оттенка
                float hueOffset = led * (float)(Math.PI * 2 / Program.LedCount);
                float hue = (baseHue + hueOffset) % (float)(Math.PI * 2);
                float normalizedHue = hue / (float)(Math.PI * 2);

                // Яркие насыщенные цвета (s=1, l=0.55 для яркости)
                var (r, g, b) = Program.HslToRgb(normalizedHue, 1f, 0.55f);

                // Центральный LED — белый с оттенком
                if (led == 0)
                {
                    float brightness = 0.7f + 0.3f * (float)Math.Sin(f * 0.1f);
                    Program.SetLed(colors, 0,
                        (byte)(r * brightness),
                        (byte)(g * brightness),
                        (byte)(b * brightness));
                }
                else
                {
                    Program.SetLed(colors, led, r, g, b);
                }
            }

            result.Add(colors.ToArray());
        }
        return result;
    }
}
