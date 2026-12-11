using System.Buffers.Binary;

namespace LedStarDemo;

/// <summary>
/// Генератор демо-эффектов для LED-звезды (21 LED, FullArray формат).
///
/// Использование:
///   dotnet run                              — эффекты по умолчанию (3 шт)
///   dotnet run --all                        — все 15 эффектов
///   dotnet run --effect CenterPulse         — один эффект
///   dotnet run --effect All --count 60      — все, по 60 кадров
///   dotnet run --list                       — список всех эффектов
/// </summary>
/// 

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
    ];

    /// <summary>Эффекты по умолчанию.</summary>
    static readonly IEffect[] DefaultEffects =
    [
        new EffectCenterPulse(),
        new EffectSpiralGalaxy(),
        new EffectShootingStar(),
        new EffectRingWave(),
    ];

    static void Main(string[] args)
    {
        // --- CLI parsing ---
        bool listMode = args.Contains("--list");
        bool allMode = args.Contains("--all");
        int? customCount = ParseIntArg(args, "--count");
        string? outputPath = ParseStringArg(args, "--output");
        string? effectFilter = ParseEffectArg(args);

        if (listMode)
        {
            Console.WriteLine("Available effects:");
            for (int i = 0; i < AllEffects.Length; i++)
                Console.WriteLine($"  {i + 1,2}. {AllEffects[i].Name}");
            return;
        }

        // --- Select effects ---
        IEffect[] effects;
        if (allMode)
            effects = AllEffects;
        else if (effectFilter != null)
        {
            var filter = effectFilter.Replace(" ", "").ToLowerInvariant();
            var found = AllEffects.FirstOrDefault(e =>
            {
                var name = e.Name.Replace(" ", "").ToLowerInvariant();
                return name == filter || name.StartsWith(filter);
            });
            if (found == null)
            {
                Console.WriteLine($"Effect '{effectFilter}' not found.");
                Console.WriteLine("Use --list to see available effects.");
                return;
            }
            effects = [found];
        }
        else
            effects = DefaultEffects;

        // --- Generate frames ---
        var frames = new List<byte[]>();
        foreach (var effect in effects)
        {
            int count = customCount ?? effect.DefaultFrames;
            Console.WriteLine($"Generating: {effect.Name} ({count} frames)");
            frames.AddRange(effect.Generate(count));
            frames.AddRange(CreateBlackFrames(5));
        }

        // --- Write output ---
        string path = outputPath ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "../../../../demo.bin");
        DemoFileWriter.Write(frames, path);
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

    /// <summary>Set LED color by index in flat byte array (R,G,B per LED).</summary>
    public static void SetLed(byte[] colors, int ledIdx, byte r, byte g, byte b)
    {
        int offset = ledIdx * 3;
        colors[offset] = r;
        colors[offset + 1] = g;
        colors[offset + 2] = b;
    }

    /// <summary>Convert HSL (h: 0-1, s: 0-1, l: 0-1) to RGB (0-255 each).</summary>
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

    static int? ParseIntArg(string[] args, string flag)
    {
        int idx = Array.IndexOf(args, flag);
        return idx >= 0 && idx + 1 < args.Length && int.TryParse(args[idx + 1], out int v) ? v : null;
    }

    static string? ParseStringArg(string[] args, string flag)
    {
        int idx = Array.IndexOf(args, flag);
        return idx >= 0 && idx + 1 < args.Length ? args[idx + 1] : null;
    }

    static string? ParseEffectArg(string[] args)
    {
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i].Equals("--effect", StringComparison.OrdinalIgnoreCase)
             || args[i].Equals("-e", StringComparison.OrdinalIgnoreCase))
            {
                if (i + 1 < args.Length) return args[i + 1];
            }
            if (args[i].StartsWith("--effect:", StringComparison.Ordinal)
             || args[i].StartsWith("-e:", StringComparison.Ordinal))
            {
                return args[i].Split(':', 2)[1];
            }
        }
        return null;
    }
}
