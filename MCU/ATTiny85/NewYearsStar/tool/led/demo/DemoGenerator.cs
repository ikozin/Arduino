using System.Buffers.Binary;

namespace LedStarDemo;

public class LedColor
{
    public byte R;
    public byte G;
    public byte B;

}
/// <summary>
/// Генератор демо-эффектов для LED-звезды (21 LED, FullArray формат).
///
/// При запуске генерирует все эффекты и сохраняет каждый в отдельный файл.
/// Файлы перезаписываются при каждом запуске.
/// </summary>

/*

                 (11)
                 
               (10)(12)
       
(07)  (08)  (09)      (13)  (14)  (15)
    (06)                      (16)
                 (00)
           (05)        (17)
                 
                 (01)
         (04)            (18)
            (02)     (20)
      (03)                  (19) 

 */
static class Program
{
    public const int LedCount = 21;
    public const byte FullArrayWithType = 0x82;
    public const byte EndMarker = 0xFF;

    /// <summary>Все доступные эффекты.</summary>
    static readonly IEffect[] AllEffects =
    [
        new EffectRainbowCascade(),
        new EffectCenterPulse(),
        new EffectStarfieldTwinkle(),
        new EffectFireFlicker(),
        new EffectSpiralGalaxy(),
        new EffectAuroraBorealis(),
        new EffectShootingStar(),
        new EffectBreathingChromatic(),
        new EffectRotatingGradient(),
        new EffectSnowfallIridescent(),
        new EffectOceanWave(),
        new EffectHeartbeatAurora(),
        new EffectFireworksBurst(),
        new EffectChameleon(),
        new EffectColorShimmer(),
        new EffectRingWave(),
        new EffectVividPrism(),
        new EffectRingWaveOut(),
        new EffectRingWaveIn(),
        new EffectRingWaveFull(),
        new EffectRunningStars(),
        new EffectStiks(),
        new EffectEffectSolidColor(),
    ];

    static void Main()
    {
        string outputDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "../../../../effects");
        Directory.CreateDirectory(outputDir);

        foreach (var effect in AllEffects)
        {
            string fileName = $"{effect.Name}.bin";
            string outputPath = Path.Combine(outputDir, fileName);

            int count = effect.DefaultFrames;
            Console.WriteLine($"Generating: {effect.Name} ({count} frames)");
            var frames = effect.Generate(count);

            DemoFileWriter.Write(frames, outputPath, effect.FrameDelayMs);
            Console.WriteLine($"  -> {outputPath}");
        }

        Console.WriteLine("\nAll effects generated.");
    }

    // ===================== BLACK FRAME PAUSE =====================

    /// <summary>Создаёт N кадров с выключенной звездой.</summary>
    static List<byte[]> CreateBlackFrames(int count)
    {
        var result = new List<byte[]>(count);
        var black = new byte[LedCount * 3];
        for (int i = 0; i < count; i++)
            result.Add(black);
        return result;
    }

    // ===================== HELPERS =====================

    /// <summary>Устанавливает цвет LED по индексу в плоском массиве (R,G,B на каждый LED).</summary>
    public static void SetLed(byte[] colors, int ledIdx, byte r, byte g, byte b)
    {
        int offset = ledIdx * 3;
        colors[offset] = r;
        colors[offset + 1] = g;
        colors[offset + 2] = b;
    }

    public static void SetLed(byte[] colors, int ledIdx, LedColor color)
    {
        int offset = ledIdx * 3;
        colors[offset] = color.R;
        colors[offset + 1] = color.G;
        colors[offset + 2] = color.B;
    }

    /// <summary>Преобразует HSL (h: 0-1, s: 0-1, l: 0-1) в RGB (0-255 каждый).</summary>
    public static (byte R, byte G, byte B) HslToRgb(float h, float s, float l)
    {
        float r, g, b;
        if (s == 0)
        {
            r = g = b = l;
        }
        else
        {
            float q = l < 0.5f ? l * (1 + s) : l + s - l * s;
            float p = 2 * l - q;
            r = HueToRgb(p, q, h + 1f / 3f);
            g = HueToRgb(p, q, h);
            b = HueToRgb(p, q, h - 1f / 3f);
        }
        return ((byte)(r * 255), (byte)(g * 255), (byte)(b * 255));
    }

    static float HueToRgb(float p, float q, float t)
    {
        if (t < 0) t += 1;
        if (t > 1) t -= 1;
        if (t < 1f / 6f) return p + (q - p) * 6 * t;
        if (t < 1f / 2f) return q;
        if (t < 2f / 3f) return p + (q - p) * (2f / 3f - t) * 6;
        return p;
    }
}
