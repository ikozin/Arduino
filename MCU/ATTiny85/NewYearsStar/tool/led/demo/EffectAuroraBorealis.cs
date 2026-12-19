namespace LedStarDemo;

/// <summary>
/// Aurora Borealis (Северное Сияние)
/// Плавные зелёные/фиолетовые/синие волны, подобно северному сиянию.
/// </summary>
sealed class EffectAuroraBorealis : IEffect
{
    public string Name => "Aurora Borealis";
    public int DefaultFrames => 50;
    public short FrameDelayMs => 100;
    public List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[Program.LedCount * 3];

        for (int f = 0; f < count; f++)
        {
            float t = f * 0.08f;

            for (int i = 0; i < Program.LedCount; i++)
            {
                float wave = (float)Math.Sin(t + i * 0.5f);
                float wave2 = (float)Math.Cos(t * 1.3f + i * 0.3f);

                float hue;
                if (wave > 0)
                    hue = 0.25f + wave * 0.15f;
                else
                    hue = 0.75f + wave2 * 0.1f;

                float sat = 0.7f + 0.3f * Math.Abs(wave);
                float lit = 0.3f + 0.4f * Math.Max(0f, wave + wave2) / 2f;

                var (r, g, b) = Program.HslToRgb(hue % 1f, sat, Math.Clamp(lit, 0f, 1f));

                if (i == 0)
                {
                    r = (byte)(50 * (0.5f + 0.5f * Math.Sin(t)));
                    g = (byte)(200 * (0.6f + 0.4f * Math.Sin(t * 0.7f)));
                    b = (byte)(100 * (0.4f + 0.6f * Math.Cos(t * 0.5f)));
                }

                Program.SetLed(colors, i, r, g, b);
            }

            result.Add(colors.ToArray());
        }
        return result;
    }
}
