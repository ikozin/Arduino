namespace LedStarDemo;

/// <summary>
/// Chameleon (Хамелеон)
/// Плавные медленные переходы цветов по всей звезде с переливающимся блеском.
/// </summary>
sealed class EffectChameleon : IEffect
{
    public string Name => "Chameleon";
    public int DefaultFrames => 30;
    public short FrameDelayMs => 100;
    public List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[Program.LedCount * 3];

        float[] paletteR = { 255, 50, 50, 255, 255 };
        float[] paletteG = { 100, 200, 50, 50, 100 };
        float[] paletteB = { 50, 50, 200, 255, 255 };
        int paletteLen = paletteR.Length;

        for (int f = 0; f < count; f++)
        {
            float t = f / (float)count;
            float globalHue = t % 1f;

            float pPos = globalHue * paletteLen;
            int pIdx = (int)pPos % paletteLen;
            int pNext = (pIdx + 1) % paletteLen;
            float pFrac = pPos - (int)pPos;

            float baseR = paletteR[pIdx] * (1f - pFrac) + paletteR[pNext] * pFrac;
            float baseG = paletteG[pIdx] * (1f - pFrac) + paletteG[pNext] * pFrac;
            float baseB = paletteB[pIdx] * (1f - pFrac) + paletteB[pNext] * pFrac;

            for (int i = 0; i < Program.LedCount; i++)
            {
                float shimmer = 0.5f + 0.5f * (float)Math.Sin(t * Math.PI * 4f + i * 0.8f);
                float variation = 0.85f + 0.15f * shimmer;

                float r = Math.Clamp(baseR * variation, 0, 255);
                float g = Math.Clamp(baseG * variation, 0, 255);
                float b = Math.Clamp(baseB * variation, 0, 255);

                if (i == 0)
                {
                    Program.SetLed(colors, 0,
                        (byte)(Math.Min(255, r * 1.2f)),
                        (byte)(Math.Min(255, g * 1.2f)),
                        (byte)(Math.Min(255, b * 1.2f)));
                }
                else
                {
                    Program.SetLed(colors, i, (byte)r, (byte)g, (byte)b);
                }
            }

            result.Add(colors.ToArray());
        }
        return result;
    }
}
