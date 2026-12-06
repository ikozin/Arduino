using System.Buffers.Binary;

namespace LedStarDemo;

/// <summary>
/// Генератор демо-эффектов для LED-звезды (21 LED, FullArray формат).
/// Формат бинарного файла:
///   [typeByte][timeLE2][R0G0B0 ... R20G20B20] ... [0xFF]
/// typeByte = 0x82 (FullArray + time)
/// timeLE2 = int16 LE, мс (минимум 100)
/// </summary>
static class Program
{
    public const int LedCount = 21;
    public const byte FullArrayWithType = 0x82; // 0x80 | 2
    public const byte EndMarker = 0xFF;

    static void Main(string[] args)
    {
        var frames = new List<byte[]>();

                // // Effect 1: Rainbow Cascade (Радужная Каскад) — 40 кадров
                // frames.AddRange(EffectRainbowCascade.Generate(40));
                // frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

        // Effect 2: Center Pulse (Пульсация Центра) — 30 кадров
        frames.AddRange(EffectCenterPulse.Generate(30));
        frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

                // // Effect 3: Starfield Twinkle (Мерцание Звёзд) — 50 кадров
                // frames.AddRange(EffectStarfieldTwinkle.Generate(50));
                // frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

                // // Effect 4: Fire Flicker (Огненное Мерцание) — 40 кадров
                // frames.AddRange(EffectFireFlicker.Generate(40));
                // frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

        // Effect 5: Spiral Galaxy (Спиральная Галактика) — 40 кадров
        frames.AddRange(EffectSpiralGalaxy.Generate(40));
        frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

                // // Effect 6: Aurora Borealis (Северное Сияние) — 50 кадров
                // frames.AddRange(EffectAuroraBorealis.Generate(50));
                // frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

        // Effect 7: Shooting Star (Падающая Звезда) — 30 кадров
        frames.AddRange(EffectShootingStar.Generate(30));
        frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

                // // Effect 8: Breathing Chromatic (Дыхание Хроматическое) — 60 кадров
                // frames.AddRange(EffectBreathingChromatic.Generate(60));
                // frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

                // // Effect 9: Rotating Gradient (Вращающийся Градиент) — 40 кадров
                // frames.AddRange(EffectRotatingGradient.Generate(40));
                // frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

                // // Effect 10: Snowfall Iridescent (Переливающийся Снег) — 50 кадров
                // frames.AddRange(EffectSnowfallIridescent.Generate(50));
                // frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

                // // Effect 11: Ocean Wave (Океанская Волна) — 40 кадров
                // frames.AddRange(EffectOceanWave.Generate(40));
                // frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

                // // Effect 12: Heartbeat Aurora (Аврора-Пульс) — 40 кадров
                // frames.AddRange(EffectHeartbeatAurora.Generate(40));
                // frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

                // // Effect 13: Fireworks Burst (Фейерверк) — 30 кадров
                // frames.AddRange(EffectFireworksBurst.Generate(30));
                // frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

                // // Effect 14: Chameleon (Хамелеон) — 50 кадров
                // frames.AddRange(EffectChameleon.Generate(50));
                // frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

                // // Effect 15: Color Shimmer (Переливание Цветов) — 60 кадров
                // frames.AddRange(EffectColorShimmer.Generate(60));

        // Write binary
        var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "../../../../demo.bin");
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        using var bw = new BinaryWriter(fs);

        foreach (var colors in frames)
        {
            bw.Write(FullArrayWithType);
            bw.Write((short)100); // 100ms minimum
            bw.Write(colors);
        }
        bw.Write(EndMarker);

        Console.WriteLine($"demo.bin written: {frames.Count} frames -> {fs.Length} bytes");
        Console.WriteLine($"Output: {path}");
    }

    // ===================== BLACK FRAME PAUSE =====================

    /// <summary>Создаёт N кадров с выключенной звездой (300ms на каждый кадр = 100ms × N).</summary>
    static List<byte[]> CreateBlackFrames(int count)
    {
        var result = new List<byte[]>(count);
        var black = new byte[LedCount * 3]; // все нули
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
}
