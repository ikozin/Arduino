namespace LedStarDemo;

/// <summary>
/// Chameleon (Хамелеон)
/// Плавные медленные переходы цветов по всей звезде с переливающимся блеском.
/// </summary>
sealed class EffectEffectSolidColor : IEffect
{
    public string Name => "Solid Color";
    public int DefaultFrames => 1;
    public short FrameDelayMs => 5000;
    public List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[Program.LedCount * 3];
        LedColor solid = new LedColor() { R = 0xFF, G = 0x00, B = 0x00};

        for (int f = 0; f < count; f++)
        {
            for (int i = 0; i < colors.Length; i += 3)
            {
                colors[i] = solid.R;
                colors[i + 1] = solid.G;
                colors[i + 2] = solid.B;
            }
            result.Add(colors.ToArray());
        }
        return result;
    }
}
