namespace LedStarDemo;

/// <summary>
/// Rainbow Cascade (Радужная Каскад)
/// Каждая точка звезды получает свой оттенок, образуя волнообразный узор.
/// </summary>
sealed class EffectRainbowCascade : IEffect
{
    public string Name => "Rainbow Cascade";
    public int DefaultFrames => 40;
    public short FrameDelayMs => 100;
    public List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[Program.LedCount * 3];

        for (int f = 0; f < count; f++)
        {
            float phase = f * (2f * (float)Math.PI / count);

            for (int point = 0; point < 5; point++)
            {
                float hue = (phase + (float)(point * Math.PI * 2 / 5)) % (2f * (float)Math.PI);
                var (r, g, b) = Program.HslToRgb(hue / (2f * (float)Math.PI), 1f, 0.5f);

                int baseIdx = point * 4 + 1;
                for (int l = 0; l < 4; l++)
                {
                    int idx = baseIdx + l;
                    float brightness = 0.5f + 0.5f * (1f - l / 3f);
                    Program.SetLed(colors, idx, (byte)(r * brightness), (byte)(g * brightness), (byte)(b * brightness));
                }
            }
            Program.SetLed(colors, 0, 80, 80, 80);

            result.Add(colors.ToArray());
        }
        return result;
    }
}
