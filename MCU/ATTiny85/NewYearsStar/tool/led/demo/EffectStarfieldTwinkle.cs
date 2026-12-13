namespace LedStarDemo;

/// <summary>
/// Starfield Twinkle (Мерцание Звёзд)
/// Случайные LED мерцают, подобно звёздам в ночном небе.
/// </summary>
sealed class EffectStarfieldTwinkle : IEffect
{
    public string Name => "Starfield Twinkle";
    public int DefaultFrames => 50;
    public short FrameDelayMs => 100;
    public List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[Program.LedCount * 3];
        var rand = new Random(42);
        var brightness = new float[Program.LedCount];

        for (int i = 0; i < Program.LedCount; i++)
            brightness[i] = rand.NextSingle();

        for (int f = 0; f < count; f++)
        {
            for (int i = 0; i < Program.LedCount; i++)
            {
                if (i == 0)
                {
                    brightness[i] = 0.7f + 0.3f * (float)Math.Sin(f * 0.05);
                }
                else
                {
                    brightness[i] += (rand.NextSingle() - 0.5f) * 0.15f;
                    brightness[i] = Math.Clamp(brightness[i], 0f, 1f);

                    if (rand.NextSingle() < 0.02f)
                        brightness[i] = rand.NextSingle() * 0.3f;
                }

                float b = brightness[i];
                Program.SetLed(colors, i, (byte)(200 * b), (byte)(210 * b), (byte)(255 * b));
            }

            result.Add(colors.ToArray());
        }
        return result;
    }
}
