namespace LedStarDemo;

/// <summary>
/// Effect 12: Heartbeat Aurora (Аврора-Пульс)
/// Aurora effect with heartbeat-like double-pulse rhythm.
/// </summary>
static class EffectHeartbeatAurora
{
    public static List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[Program.LedCount * 3];

        for (int f = 0; f < count; f++)
        {
            float t = f * 0.06f;

            // Heartbeat: two quick pulses then a pause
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
                    hue = 0.3f + wave * 0.12f; // green
                else
                    hue = 0.7f + wave2 * 0.1f; // purple

                float sat = 0.7f + 0.3f * Math.Abs(wave);
                float lit = 0.2f + 0.5f * Math.Max(0f, glow) + 0.15f * (1f + wave) * 0.5f;

                var (r, g, b) = Program.HslToRgb(hue % 1f, sat, Math.Clamp(lit, 0f, 1f));

                if (i == 0)
                {
                    // Center pulses brighter with heartbeat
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
