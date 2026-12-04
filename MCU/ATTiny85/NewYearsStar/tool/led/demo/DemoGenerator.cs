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

                // // Effect 1: Rainbow Cascade (Радужная Каскад) — 40 кадров
                // frames.AddRange(EffectRainbowCascade(40));
                // frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

        // Effect 2: Center Pulse (Пульсация Центра) — 30 кадров
        frames.AddRange(EffectCenterPulse(30));
        frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

                // // Effect 3: Starfield Twinkle (Мерцание Звёзд) — 50 кадров
                // frames.AddRange(EffectStarfieldTwinkle(50));
                // frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

                // // Effect 4: Fire Flicker (Огненное Мерцание) — 40 кадров
                // frames.AddRange(EffectFireFlicker(40));
                // frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

        // Effect 5: Spiral Galaxy (Спиральная Галактика) — 40 кадров
        frames.AddRange(EffectSpiralGalaxy(40));
        frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

                // // Effect 6: Aurora Borealis (Северное Сияние) — 50 кадров
                // frames.AddRange(EffectAuroraBorealis(50));
                // frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

        // Effect 7: Shooting Star (Падающая Звезда) — 30 кадров
        frames.AddRange(EffectShootingStar(30));
        frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

                // // Effect 8: Breathing Chromatic (Дыхание Хроматическое) — 60 кадров
                // frames.AddRange(EffectBreathingChromatic(60));
                // frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

                // // Effect 9: Rotating Gradient (Вращающийся Градиент) — 40 кадров
                // frames.AddRange(EffectRotatingGradient(40));
                // frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

                // // Effect 10: Snowfall Iridescent (Переливающийся Снег) — 50 кадров
                // frames.AddRange(EffectSnowfallIridescent(50));
                // frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

                // // Effect 11: Ocean Wave (Океанская Волна) — 40 кадров
                // frames.AddRange(EffectOceanWave(40));
                // frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

                // // Effect 12: Heartbeat Aurora (Аврора-Пульс) — 40 кадров
                // frames.AddRange(EffectHeartbeatAurora(40));
                // frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

                // // Effect 13: Fireworks Burst (Фейерверк) — 30 кадров
                // frames.AddRange(EffectFireworksBurst(30));
                // frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

                // // Effect 14: Chameleon (Хамелеон) — 50 кадров
                // frames.AddRange(EffectChameleon(50));
                // frames.AddRange(CreateBlackFrames(3)); // 300ms пауза

                // // Effect 15: Color Shimmer (Переливание Цветов) — 60 кадров
                // frames.AddRange(EffectColorShimmer(60));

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

            SetLed(colors, 0, (byte)(255 * pulse), (byte)(0 * pulse), (byte)(0 * pulse));

            for (int point = 0; point < 5; point++)
            {
                int baseIdx = point * 4 + 1;
                for (int l = 0; l < 4; l++)
                {
                    int idx = baseIdx + l;
                    float dist = (l + 1) / 4f;
                    float wave = Math.Max(0f, pulse - dist * 0.3f);

                    SetLed(colors, idx, (byte)(255 * wave), (byte)(0 * wave), (byte)(0 * wave));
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

    // ===================== EFFECT 8: Breathing Chromatic =====================
    // Slow breathing color cycle across all LEDs with smooth HSL transitions.
    static List<byte[]> EffectBreathingChromatic(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[LedCount * 3];

        for (int f = 0; f < count; f++)
        {
            float t = f / (float)count;
            float breathe = 0.3f + 0.7f * (0.5f + 0.5f * (float)Math.Sin(t * Math.PI * 2));

            // Sweep hue across the full spectrum
            float baseHue = t % 1f;

            SetLed(colors, 0,
                (byte)(255 * breathe), (byte)(255 * breathe), (byte)(255 * breathe));

            for (int i = 1; i < LedCount; i++)
            {
                float hue = (baseHue + i * 0.04f) % 1f;
                var (r, g, b) = HslToRgb(hue, 0.9f, 0.35f + 0.3f * breathe);
                SetLed(colors, i, r, g, b);
            }

            result.Add(colors.ToArray());
        }
        return result;
    }

    // ===================== EFFECT 9: Rotating Gradient =====================
    // A smooth rainbow gradient rotates around the star outline.
    static List<byte[]> EffectRotatingGradient(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[LedCount * 3];

        for (int f = 0; f < count; f++)
        {
            float rot = f * 0.05f; // rotation speed

            SetLed(colors, 0, 255, 255, 255);

            for (int i = 1; i < LedCount; i++)
            {
                float hue = (rot + i * 0.05f) % 1f;
                var (r, g, b) = HslToRgb(hue, 1f, 0.55f);
                SetLed(colors, i, r, g, b);
            }

            result.Add(colors.ToArray());
        }
        return result;
    }

    // ===================== EFFECT 10: Snowfall Iridescent =====================
    // Falling "snowflakes" with iridescent color shifts on each LED.
    static List<byte[]> EffectSnowfallIridescent(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[LedCount * 3];
        var rand = new Random(77);

        // Per-LED iridescent base hue offset
        var iriHue = new float[LedCount];
        for (int i = 0; i < LedCount; i++)
            iriHue[i] = rand.NextSingle();

        for (int f = 0; f < count; f++)
        {
            float t = f * 0.03f;

            for (int i = 0; i < LedCount; i++)
            {
                float shimmer = 0.5f + 0.5f * (float)Math.Sin(t * 3f + i * 1.7f);
                float sparkle = (float)Math.Pow(shimmer, 3f); // sharper peaks

                float hue = (iriHue[i] + t * 0.2f) % 1f;
                var (r, g, b) = HslToRgb(hue, 0.6f + 0.4f * sparkle, 0.2f + 0.6f * sparkle);

                if (i == 0)
                {
                    // Center: soft white-silver
                    float centerBright = 0.5f + 0.5f * (float)Math.Sin(t * 2f);
                    SetLed(colors, 0,
                        (byte)(180 * centerBright),
                        (byte)(190 * centerBright),
                        (byte)(220 * centerBright));
                }
                else
                {
                    SetLed(colors, i, r, g, b);
                }
            }

            result.Add(colors.ToArray());
        }
        return result;
    }

    // ===================== EFFECT 11: Ocean Wave =====================
    // Flowing blue/cyan/teal wave along the star outline.
    static List<byte[]> EffectOceanWave(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[LedCount * 3];

        for (int f = 0; f < count; f++)
        {
            float t = f * 0.1f;

            for (int i = 0; i < LedCount; i++)
            {
                float wave1 = (float)Math.Sin(t + i * 0.6f);
                float wave2 = (float)Math.Sin(t * 1.5f + i * 0.4f);
                float combined = (wave1 + wave2) * 0.5f;

                float hue = 0.5f + combined * 0.08f; // cyan-teal range
                float sat = 0.8f + 0.2f * Math.Max(0f, combined);
                float lit = 0.25f + 0.35f * Math.Max(0f, combined);

                var (r, g, b) = HslToRgb(hue % 1f, sat, Math.Clamp(lit, 0f, 1f));

                if (i == 0)
                {
                    float centerWave = 0.5f + 0.5f * (float)Math.Sin(t * 0.7f);
                    SetLed(colors, 0,
                        (byte)(30 * centerWave),
                        (byte)(160 * centerWave),
                        (byte)(200 * centerWave));
                }

                SetLed(colors, i, r, g, b);
            }

            result.Add(colors.ToArray());
        }
        return result;
    }

    // ===================== EFFECT 12: Heartbeat Aurora =====================
    // Aurora effect with heartbeat-like double-pulse rhythm.
    static List<byte[]> EffectHeartbeatAurora(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[LedCount * 3];

        for (int f = 0; f < count; f++)
        {
            float t = f * 0.06f;

            // Heartbeat: two quick pulses then a pause
            float beatPhase = f % count;
            float beat = 0f;
            if (beatPhase < 5f)
                beat = (float)Math.Sin(beatPhase * Math.PI / 5f);
            else if (beatPhase < 10f)
                beat = 0.6f * (float)Math.Sin((beatPhase - 5f) * Math.PI / 5f);

            float glow = beat * 0.8f;

            for (int i = 0; i < LedCount; i++)
            {
                float wave = (float)Math.Sin(t + i * 0.45f);
                float wave2 = (float)Math.Cos(t * 0.8f + i * 0.55f);

                float hue;
                if (wave > 0)
                    hue = 0.3f + wave * 0.12f; // green
                else
                    hue = 0.7f + wave2 * 0.1f; // purple

                float sat = 0.7f + 0.3f * Math.Abs(wave);
                float lit = 0.2f + 0.5f * Math.Max(0f, glow) + 0.15f * (1f + wave) * 0.5f;

                var (r, g, b) = HslToRgb(hue % 1f, sat, Math.Clamp(lit, 0f, 1f));

                if (i == 0)
                {
                    // Center pulses brighter with heartbeat
                    float cb = 0.3f + 0.7f * beat;
                    SetLed(colors, 0,
                        (byte)(80 * cb),
                        (byte)(240 * cb),
                        (byte)(160 * cb));
                }

                SetLed(colors, i, r, g, b);
            }

            result.Add(colors.ToArray());
        }
        return result;
    }

    // ===================== EFFECT 13: Fireworks Burst =====================
    // Sequential bursts radiating from center, like fireworks.
    static List<byte[]> EffectFireworksBurst(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[LedCount * 3];
        var rand = new Random(2024);

        for (int f = 0; f < count; f++)
        {
            Array.Fill(colors, (byte)0);

            float t = f / (float)count;
            // Multiple burst cycles
            int burstCycle = (int)(t * 4); // 4 bursts
            float burstProgress = (t * 4) - burstCycle; // 0..1 within each burst

            // Each burst has a different color
            float[] burstHues = { 0f, 0.15f, 0.55f, 0.8f }; // red, gold, cyan, magenta
            float hue = burstHues[burstCycle % 4];

            // Expansion wave
            float expand = Math.Clamp(burstProgress * 2.5f, 0f, 1f);
            float fade = burstProgress > 0.5f ? 1f - (burstProgress - 0.5f) * 2f : 1f;

            // Center: bright flash at burst start
            if (burstProgress < 0.15f)
            {
                float flash = 1f - burstProgress / 0.15f;
                SetLed(colors, 0,
                    (byte)(255 * flash),
                    (byte)(255 * flash),
                    (byte)(255 * flash));
            }

            // Radiate outward along each arm
            for (int point = 0; point < 5; point++)
            {
                int baseIdx = point * 4 + 1;
                for (int l = 0; l < 4; l++)
                {
                    int idx = baseIdx + l;
                    float dist = (l + 1) / 4f;

                    if (expand >= dist && fade > 0f)
                    {
                        float intensity = (1f - dist / expand) * fade;
                        float localHue = (hue + dist * 0.1f + l * 0.02f) % 1f;
                        var (r, g, b) = HslToRgb(localHue, 0.9f, 0.3f + 0.5f * intensity);
                        SetLed(colors, idx,
                            (byte)(r * intensity),
                            (byte)(g * intensity),
                            (byte)(b * intensity));
                    }
                }
            }

            result.Add(colors.ToArray());
        }
        return result;
    }

    // ===================== EFFECT 14: Chameleon =====================
    // Smooth, slow color transitions across the entire star with iridescent shimmer.
    static List<byte[]> EffectChameleon(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[LedCount * 3];

        // Smooth color palette: warm → cool → warm cycle
        float[] paletteR = { 255, 50, 50, 255, 255 };
        float[] paletteG = { 100, 200, 50, 50, 100 };
        float[] paletteB = { 50, 50, 200, 255, 255 };
        int paletteLen = paletteR.Length;

        for (int f = 0; f < count; f++)
        {
            float t = f / (float)count;
            float globalHue = t % 1f;

            // Interpolate palette
            float pPos = globalHue * paletteLen;
            int pIdx = (int)pPos % paletteLen;
            int pNext = (pIdx + 1) % paletteLen;
            float pFrac = pPos - (int)pPos;

            float baseR = paletteR[pIdx] * (1f - pFrac) + paletteR[pNext] * pFrac;
            float baseG = paletteG[pIdx] * (1f - pFrac) + paletteG[pNext] * pFrac;
            float baseB = paletteB[pIdx] * (1f - pFrac) + paletteB[pNext] * pFrac;

            for (int i = 0; i < LedCount; i++)
            {
                float shimmer = 0.5f + 0.5f * (float)Math.Sin(t * Math.PI * 4f + i * 0.8f);
                float variation = 0.85f + 0.15f * shimmer;

                float r = Math.Clamp(baseR * variation, 0, 255);
                float g = Math.Clamp(baseG * variation, 0, 255);
                float b = Math.Clamp(baseB * variation, 0, 255);

                if (i == 0)
                {
                    // Center: brighter, slightly shifted
                    SetLed(colors, 0,
                        (byte)(Math.Min(255, r * 1.2f)),
                        (byte)(Math.Min(255, g * 1.2f)),
                        (byte)(Math.Min(255, b * 1.2f)));
                }
                else
                {
                    SetLed(colors, i, (byte)r, (byte)g, (byte)b);
                }
            }

            result.Add(colors.ToArray());
        }
        return result;
    }

    // ===================== EFFECT 15: Color Shimmer =====================
    // Smooth, continuous color shimmer across all LEDs.
    // Each LED cycles through the full hue spectrum with a phase offset,
    // creating a flowing iridescent rainbow effect.
    static List<byte[]> EffectColorShimmer(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[LedCount * 3];

        for (int f = 0; f < count; f++)
        {
            float t = f / (float)count;
            float globalHue = t % 1f; // full spectrum over the animation

            for (int i = 0; i < LedCount; i++)
            {
                // Phase offset per LED creates the flowing wave
                float hue = (globalHue + i * 0.048f) % 1f;

                // Saturation and lightness for iridescent feel
                float sat = 0.85f + 0.15f * (float)Math.Sin(t * Math.PI * 2f + i * 0.5f);
                float lit = 0.45f + 0.15f * (float)Math.Sin(t * Math.PI * 4f + i * 0.3f);

                var (r, g, b) = HslToRgb(hue, sat, lit);

                if (i == 0)
                {
                    // Center: brighter, white-leaning
                    float centerBright = 0.7f + 0.3f * (float)Math.Sin(t * Math.PI * 2f);
                    SetLed(colors, 0,
                        (byte)(255 * centerBright),
                        (byte)(255 * centerBright),
                        (byte)(255 * centerBright));
                }
                else
                {
                    SetLed(colors, i, r, g, b);
                }
            }

            result.Add(colors.ToArray());
        }
        return result;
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
