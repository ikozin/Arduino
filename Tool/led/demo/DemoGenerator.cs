using System.Buffers.Binary;

namespace LedStarDemo;

/// <summary>
/// Генератор демо-эффектов для LED-звезды (21 LED, FullArray формат).
/// Формат бинарного файла:
///   [typeByte][timeLE2][R0G0B0 ... R20G20B20] ... [0xFF]
/// typeByte = 0x82 (FullArray + time)
/// timeLE2 = int16 LE, мс (минимум 100)
/// </summary>
class Program
{
    const int LedCount = 21;
    const byte FullArrayWithType = 0x82; // 0x80 | 2
    const byte EndMarker = 0xFF;

    static void Main(string[] args)
    {
        var frames = new List<byte[]>();

        // Effect 1: Rainbow Cascade (Радужная Каскад) — 40 кадров
        frames.AddRange(EffectRainbowCascade(40));

        // Effect 2: Center Pulse (Пульсация Центра) — 30 кадров
        frames.AddRange(EffectCenterPulse(30));

        // Effect 3: Starfield Twinkle (Мерцание Звёзд) — 50 кадров
        frames.AddRange(EffectStarfieldTwinkle(50));

        // Effect 4: Fire Flicker (Огненное Мерцание) — 40 кадров
        frames.AddRange(EffectFireFlicker(40));

        // Effect 5: Spiral Galaxy (Спиральная Галактика) — 40 кадров
        frames.AddRange(EffectSpiralGalaxy(40));

        // Effect 6: Aurora Borealis (Северное Сияние) — 50 кадров
        frames.AddRange(EffectAuroraBorealis(50));

        // Effect 7: Shooting Star (Падающая Звезда) — 30 кадров
        frames.AddRange(EffectShootingStar(30));

        // Write binary
        var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "demo.bin");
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

    // ===================== EFFECT 1: Rainbow Cascade =====================
    // Each star point gets a different hue, flowing in a wave pattern.
    static List<byte[]> EffectRainbowCascade(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[LedCount * 3];
        // Init to black
        for (int i = 0; i < colors.Length; i++) colors[i] = 0;

        for (int f = 0; f < count; f++)
        {
            float phase = f * (2f * (float)Math.PI / count);

            for (int point = 0; point < 5; point++)
            {
                float hue = (phase + (float)(point * Math.PI * 2 / 5)) % (2f * (float)Math.PI);
                var (r, g, b) = HslToRgb(hue / (2f * (float)Math.PI), 1f, 0.5f);

                int baseIdx = point * 4 + 1;
                for (int l = 0; l < 4; l++)
                {
                    int idx = baseIdx + l;
                    float brightness = 0.5f + 0.5f * (1f - l / 3f);
                    SetLed(colors, idx, (byte)(r * brightness), (byte)(g * brightness), (byte)(b * brightness));
                }
            }
            // Center LED: soft warm
            SetLed(colors, 0, 80, 80, 80);

            result.Add(colors.ToArray());
        }
        return result;
    }

    // ===================== EFFECT 2: Center Pulse =====================
    // Light pulses outward from center, then fades back.
    static List<byte[]> EffectCenterPulse(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[LedCount * 3];

        for (int f = 0; f < count; f++)
        {
            float t = f / (float)(count - 1);
            float pulse = (float)Math.Sin(t * Math.PI);

            SetLed(colors, 0, (byte)(255 * pulse), (byte)(255 * pulse), (byte)(255 * pulse));

            for (int point = 0; point < 5; point++)
            {
                int baseIdx = point * 4 + 1;
                for (int l = 0; l < 4; l++)
                {
                    int idx = baseIdx + l;
                    float dist = (l + 1) / 4f;
                    float wave = Math.Max(0f, pulse - dist * 0.3f);

                    SetLed(colors, idx, (byte)(255 * wave), (byte)(220 * wave), (byte)(150 * wave));
                }
            }

            result.Add(colors.ToArray());
        }
        return result;
    }

    // ===================== EFFECT 3: Starfield Twinkle =====================
    // Random LEDs twinkle like stars in the night sky.
    static List<byte[]> EffectStarfieldTwinkle(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[LedCount * 3];
        var rand = new Random(42);
        var brightness = new float[LedCount];

        for (int i = 0; i < LedCount; i++)
            brightness[i] = rand.NextSingle();

        for (int f = 0; f < count; f++)
        {
            for (int i = 0; i < LedCount; i++)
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
                SetLed(colors, i, (byte)(200 * b), (byte)(210 * b), (byte)(255 * b));
            }

            result.Add(colors.ToArray());
        }
        return result;
    }

    // ===================== EFFECT 4: Fire Flicker =====================
    // Warm fire-like effect with reds, oranges, and yellows.
    static List<byte[]> EffectFireFlicker(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[LedCount * 3];
        var rand = new Random(123);

        for (int f = 0; f < count; f++)
        {
            for (int i = 0; i < LedCount; i++)
            {
                float baseH = rand.NextSingle() * 0.12f;
                var (r, g, b) = HslToRgb(baseH, 0.9f, 0.3f + rand.NextSingle() * 0.4f);

                if (i == 0)
                {
                    r = (byte)(255 * (0.8f + rand.NextSingle() * 0.2f));
                    g = (byte)(180 * (0.7f + rand.NextSingle() * 0.3f));
                    b = (byte)(30 * rand.NextSingle());
                }

                SetLed(colors, i, r, g, b);
            }

            result.Add(colors.ToArray());
        }
        return result;
    }

    // ===================== EFFECT 5: Spiral Galaxy =====================
    // LEDs form a spiral pattern, rotating with rainbow colors.
    static List<byte[]> EffectSpiralGalaxy(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[LedCount * 3];

        for (int f = 0; f < count; f++)
        {
            float rot = f * 0.15f;

            SetLed(colors, 0, 200, 200, 255);

            for (int point = 0; point < 5; point++)
            {
                int baseIdx = point * 4 + 1;
                for (int l = 0; l < 4; l++)
                {
                    int idx = baseIdx + l;
                    float hue = (rot + idx * 0.3f) % 1f;
                    var (r, g, b) = HslToRgb(hue, 0.8f, 0.4f + 0.3f * (1f - l / 3f));
                    SetLed(colors, idx, r, g, b);
                }
            }

            result.Add(colors.ToArray());
        }
        return result;
    }

    // ===================== EFFECT 6: Aurora Borealis =====================
    // Flowing green/purple/blue waves, like northern lights.
    static List<byte[]> EffectAuroraBorealis(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[LedCount * 3];

        for (int f = 0; f < count; f++)
        {
            float t = f * 0.08f;

            for (int i = 0; i < LedCount; i++)
            {
                float wave = (float)Math.Sin(t + i * 0.5f);
                float wave2 = (float)Math.Cos(t * 1.3f + i * 0.3f);

                float hue;
                if (wave > 0)
                    hue = 0.25f + wave * 0.15f;
                else
                    hue = 0.75f + wave2 * 0.1f;

                float sat = 0.7f + 0.3f * Math.Abs(wave);
                float lit = 0.3f + 0.4f * Math.Max(0f, wave + wave2) / 2f;

                var (r, g, b) = HslToRgb(hue % 1f, sat, Math.Clamp(lit, 0f, 1f));

                if (i == 0)
                {
                    r = (byte)(50 * (0.5f + 0.5f * Math.Sin(t)));
                    g = (byte)(200 * (0.6f + 0.4f * Math.Sin(t * 0.7f)));
                    b = (byte)(100 * (0.4f + 0.6f * Math.Cos(t * 0.5f)));
                }

                SetLed(colors, i, r, g, b);
            }

            result.Add(colors.ToArray());
        }
        return result;
    }

    // ===================== EFFECT 7: Shooting Star =====================
    // A bright "comet" sweeps around the star points, leaving a trail.
    static List<byte[]> EffectShootingStar(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[LedCount * 3];

        for (int f = 0; f < count; f++)
        {
            // Reset to black
            Array.Fill(colors, (byte)0);

            float pos = f * 20f / count;
            int headIdx = (int)pos % 20 + 1;
            float frac = pos - (int)pos;

            // Head: bright white-blue
            SetLed(colors, headIdx, 255, 255, 240);

            // Trail: 3 LEDs behind, fading
            for (int t = 1; t <= 3; t++)
            {
                int trailIdx = ((headIdx - 1 - t) % 20 + 20) % 20 + 1;
                float intensity = (1f - t / 4f) * (1f - frac);
                if (intensity > 0)
                {
                    SetLed(colors, trailIdx,
                        (byte)(255 * intensity),
                        (byte)(180 * intensity),
                        (byte)(80 * intensity));
                }
            }

            // Center: subtle glow
            SetLed(colors, 0, 40, 40, 50);

            result.Add(colors.ToArray());
        }
        return result;
    }

    // ===================== HELPERS =====================

    /// <summary>Set LED color by index in flat byte array (R,G,B per LED).</summary>
    static void SetLed(byte[] colors, int ledIdx, byte r, byte g, byte b)
    {
        int offset = ledIdx * 3;
        colors[offset] = r;
        colors[offset + 1] = g;
        colors[offset + 2] = b;
    }

    /// <summary>Convert HSL (h: 0-1, s: 0-1, l: 0-1) to RGB (0-255 each).</summary>
    static (byte R, byte G, byte B) HslToRgb(float h, float s, float l)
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
