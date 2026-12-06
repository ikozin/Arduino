namespace LedStarDemo;

/// <summary>
/// Effect 9: Rotating Gradient (Вращающийся Градиент)
/// A smooth rainbow gradient rotates around the star outline.
/// </summary>
sealed class EffectRotatingGradient : IEffect
{
    public string Name => "Rotating Gradient";
    public int DefaultFrames => 40;

    public List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[Program.LedCount * 3];

        for (int f = 0; f < count; f++)
        {
            float rot = f * 0.05f;

            Program.SetLed(colors, 0, 255, 255, 255);

            for (int i = 1; i < Program.LedCount; i++)
            {
                float hue = (rot + i * 0.05f) % 1f;
                var (r, g, b) = Program.HslToRgb(hue, 1f, 0.55f);
                Program.SetLed(colors, i, r, g, b);
            }

            result.Add(colors.ToArray());
        }
        return result;
    }
}
