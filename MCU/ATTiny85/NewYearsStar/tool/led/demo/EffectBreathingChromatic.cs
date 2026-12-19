namespace LedStarDemo;

/// <summary>
/// Breathing Chromatic (Дыхание Хроматическое)
/// Медленный цикл смены цвета всех LED с плавными HSL-переходами.
/// </summary>
sealed class EffectBreathingChromatic : IEffect
{
    public string Name => "Breathing Chromatic";
    public int DefaultFrames => 60;
    public short FrameDelayMs => 100;
    public List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[Program.LedCount * 3];

        for (int f = 0; f < count; f++)
        {
            float t = f / (float)count;
            float breathe = 0.3f + 0.7f * (0.5f + 0.5f * (float)Math.Sin(t * Math.PI * 2));

            float baseHue = t % 1f;

            Program.SetLed(colors, 0,
                (byte)(255 * breathe), (byte)(255 * breathe), (byte)(255 * breathe));

            for (int i = 1; i < Program.LedCount; i++)
            {
                float hue = (baseHue + i * 0.04f) % 1f;
                var (r, g, b) = Program.HslToRgb(hue, 0.9f, 0.35f + 0.3f * breathe);
                Program.SetLed(colors, i, r, g, b);
            }

            result.Add(colors.ToArray());
        }
        return result;
    }
}
