namespace LedStarDemo;

/// <summary>
/// Heartbeat Aurora (Аврора-Пульс)
/// Эффект северного сияния с ритмом двойного пульса, как у сердца.
/// </summary>
sealed class EffectHeartbeatAurora : IEffect
{
    public string Name => "Heartbeat Aurora";
    public int DefaultFrames => 40;
    public short FrameDelayMs => 100;
    public List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[Program.LedCount * 3];

        for (int f = 0; f < count; f++)
        {
            float t = f * 0.06f;

            float beatPhase = f % count;
            float beat = 0f;
            if (beatPhase < 5f)
                beat = (float)Math.Sin(beatPhase * Math.PI / 5f);
            else if (beatPhase < 10f)
                beat = 0.6f * (float)Math.Sin((beatPhase - 5f) * Math.PI / 5f);

            float glow = beat * 0.8f;

            for (int i = 0; i < Program.LedCount; i++)
            {
                float wave = (float)Math.Sin(t + i * 0.45f);
                float wave2 = (float)Math.Cos(t * 0.8f + i * 0.55f);

                float hue;
                if (wave > 0)
                    hue = 0.3f + wave * 0.12f;
                else
                    hue = 0.7f + wave2 * 0.1f;

                float sat = 0.7f + 0.3f * Math.Abs(wave);
                float lit = 0.2f + 0.5f * Math.Max(0f, glow) + 0.15f * (1f + wave) * 0.5f;

                var (r, g, b) = Program.HslToRgb(hue % 1f, sat, Math.Clamp(lit, 0f, 1f));

                if (i == 0)
                {
                    float cb = 0.3f + 0.7f * beat;
                    Program.SetLed(colors, 0,
                        (byte)(80 * cb),
                        (byte)(240 * cb),
                        (byte)(160 * cb));
                }

                Program.SetLed(colors, i, r, g, b);
            }

            result.Add(colors.ToArray());
        }
        return result;
    }
}
