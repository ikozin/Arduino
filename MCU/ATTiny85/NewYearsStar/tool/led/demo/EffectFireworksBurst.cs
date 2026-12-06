namespace LedStarDemo;

/// <summary>
/// Effect 13: Fireworks Burst (Фейерверк)
/// Sequential bursts radiating from center, like fireworks.
/// </summary>
static class EffectFireworksBurst
{
    public static List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[Program.LedCount * 3];
        var rand = new Random(2024);

        for (int f = 0; f < count; f++)
        {
            Array.Fill(colors, (byte)0);

            float t = f / (float)count;
            // Multiple burst cycles
            int burstCycle = (int)(t * 4); // 4 bursts
            float burstProgress = (t * 4) - burstCycle; // 0..1 within each burst

            // Each burst has a different color
            float[] burstHues = { 0f, 0.15f, 0.55f, 0.8f }; // red, gold, cyan, magenta
            float hue = burstHues[burstCycle % 4];

            // Expansion wave
            float expand = Math.Clamp(burstProgress * 2.5f, 0f, 1f);
            float fade = burstProgress > 0.5f ? 1f - (burstProgress - 0.5f) * 2f : 1f;

            // Center: bright flash at burst start
            if (burstProgress < 0.15f)
            {
                float flash = 1f - burstProgress / 0.15f;
                Program.SetLed(colors, 0,
                    (byte)(255 * flash),
                    (byte)(255 * flash),
                    (byte)(255 * flash));
            }

            // Radiate outward along each arm
            for (int point = 0; point < 5; point++)
            {
                int baseIdx = point * 4 + 1;
                for (int l = 0; l < 4; l++)
                {
                    int idx = baseIdx + l;
                    float dist = (l + 1) / 4f;

                    if (expand >= dist && fade > 0f)
                    {
                        float intensity = (1f - dist / expand) * fade;
                        float localHue = (hue + dist * 0.1f + l * 0.02f) % 1f;
                        var (r, g, b) = Program.HslToRgb(localHue, 0.9f, 0.3f + 0.5f * intensity);
                        Program.SetLed(colors, idx,
                            (byte)(r * intensity),
                            (byte)(g * intensity),
                            (byte)(b * intensity));
                    }
                }
            }

            result.Add(colors.ToArray());
        }
        return result;
    }
}
