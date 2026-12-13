namespace LedStarDemo;

/// <summary>
/// Spiral Galaxy (Спиральная Галактика)
/// LED образуют спиральный узор, вращающийся с радужными цветами.
/// </summary>
sealed class EffectSpiralGalaxy : IEffect
{
    public string Name => "Spiral Galaxy";
    public int DefaultFrames => 120;
    public short FrameDelayMs => 400;
    public List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[Program.LedCount * 3];

        for (int f = 0; f < count; f++)
        {
            float rot = f * 0.15f;

            Program.SetLed(colors, 0, 200, 200, 255);

            for (int point = 0; point < 5; point++)
            {
                int baseIdx = point * 4 + 1;
                for (int l = 0; l < 4; l++)
                {
                    int idx = baseIdx + l;
                    float hue = (rot + idx * 0.3f) % 1f;
                    var (r, g, b) = Program.HslToRgb(hue, 0.8f, 0.4f + 0.3f * (1f - l / 3f));
                    Program.SetLed(colors, idx, r, g, b);
                }
            }

            result.Add(colors.ToArray());
        }
        return result;
    }
}
