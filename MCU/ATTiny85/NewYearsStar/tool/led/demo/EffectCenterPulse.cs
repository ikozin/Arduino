namespace LedStarDemo;

/// <summary>
/// Center Pulse (Пульсация Центра)
/// Световые импульсы расходятся от центра и затухают.
/// </summary>
sealed class EffectCenterPulse : IEffect
{
    public string Name => "Center Pulse";
    public int DefaultFrames => 20;
    public short FrameDelayMs => 70;
    public List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[Program.LedCount * 3];

        for (int f = 0; f < count; f++)
        {
            float t = f / (float)(count - 1);
            float pulse = (float)Math.Sin(t * Math.PI);

            Program.SetLed(colors, 0, (byte)(255 * pulse), (byte)(0 * pulse), (byte)(0 * pulse));

            for (int point = 0; point < 5; point++)
            {
                int baseIdx = point * 4 + 1;
                for (int l = 0; l < 4; l++)
                {
                    int idx = baseIdx + l;
                    float dist = (l + 1) / 4f;
                    float wave = Math.Max(0f, pulse - dist * 0.3f);

                    Program.SetLed(colors, idx, (byte)(255 * wave), (byte)(0 * wave), (byte)(0 * wave));
                }
            }

            result.Add(colors.ToArray());
        }
        return result;
    }
}
