namespace LedStarDemo;

/// <summary>
/// Fire Flicker (Огненное Мерцание)
/// Тёплый эффект, имитирующий пламя: красные, оранжевые и жёлтые оттенки.
/// </summary>
sealed class EffectFireFlicker : IEffect
{
    public string Name => "Fire Flicker";
    public int DefaultFrames => 40;
    public short FrameDelayMs => 100;
    public List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[Program.LedCount * 3];
        var rand = new Random(123);

        for (int f = 0; f < count; f++)
        {
            for (int i = 0; i < Program.LedCount; i++)
            {
                float baseH = rand.NextSingle() * 0.12f;
                var (r, g, b) = Program.HslToRgb(baseH, 0.9f, 0.3f + rand.NextSingle() * 0.4f);

                if (i == 0)
                {
                    r = (byte)(255 * (0.8f + rand.NextSingle() * 0.2f));
                    g = (byte)(180 * (0.7f + rand.NextSingle() * 0.3f));
                    b = (byte)(30 * rand.NextSingle());
                }

                Program.SetLed(colors, i, r, g, b);
            }

            result.Add(colors.ToArray());
        }
        return result;
    }
}
