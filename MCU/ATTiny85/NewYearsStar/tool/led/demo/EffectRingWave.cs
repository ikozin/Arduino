namespace LedStarDemo;

/// <summary>
/// Effect 16: Ring Wave (Кольцевая Волна)
/// Цветовая волна распространяется от центра к краям по кольцам светодиодов.
///
/// Структура колец:
///   Кольцо 0: [0]                    — центр
///   Кольцо 1: [1, 5, 9, 13, 17]     — 5 LED
///   Кольцо 2: [2, 4, 6, 8, 10, 12, 14, 16, 18, 20] — 10 LED
///   Кольцо 3: [3, 7, 11, 15, 19]    — 5 LED
///
/// Улучшения:
///   - Плавная формула интенсивности: 1 - dist * fade
///   - Белое свечение на пиковом кольце (ореол)
///   - Синусоидальные переходы между шагами
///   - 8 уникальных шагов (пик R0→R3→R0)
/// </summary>
sealed class EffectRingWave : IEffect
{
    public string Name => "Ring Wave";
    public int DefaultFrames => 60;

    // Структура колец: индекс LED -> кольцо
    static readonly int[] LedRing = [0, 1, 2, 3, 2, 1, 2, 3, 2, 1, 2, 3, 2, 1, 2, 3, 2, 1, 2, 3, 2];

    /// <summary>
    /// Применяет цветной и белый (свечение) каналы к LED указанного кольца.
    /// </summary>
    static void ApplyRing(byte[] colors, int ring, float colorIntensity, float glowIntensity,
                          byte r, byte g, byte b)
    {
        for (int led = 0; led < Program.LedCount; led++)
        {
            if (LedRing[led] == ring)
            {
                byte cr = (byte)(r * colorIntensity);
                byte cg = (byte)(g * colorIntensity);
                byte cb = (byte)(b * colorIntensity);

                // Белое свечение поверх основного цвета
                byte glow = (byte)(255 * glowIntensity);
                cr = (byte)Math.Min(255, cr + glow);
                cg = (byte)Math.Min(255, cg + glow);
                cb = (byte)Math.Min(255, cb + glow);

                Program.SetLed(colors, led, cr, cg, cb);
            }
        }
    }

    /// <summary>
    /// Вычисляет интенсивность для кольца на основе позиции пика и расстояния.
    /// </summary>
    /// <param name="peakRing">Кольцо с пиком (0-3).</param>
    /// <param name="ring">Проверяемое кольцо.</param>
    /// <param name="fade">Коэффициент затухания (0.2-0.3).</param>
    /// <returns>Интенсивность 0..1.</returns>
    static float ComputeIntensity(int peakRing, int ring, float fade)
    {
        int dist = Math.Abs(peakRing - ring);
        float intensity = 1f - dist * fade;
        return Math.Clamp(intensity, 0f, 1f);
    }

    public List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[Program.LedCount * 3];

        // 8 шагов: пик проходит R0→R3→R0 (туда-обратно)
        const int TotalSteps = 8;
        // Фазовый сдвиг для синусоидального "дыхания"
        float phaseOffset = 0f;

        for (int f = 0; f < count; f++)
        {
            Array.Fill(colors, (byte)0);

            // Непрерывная фаза: от 0 до 1 за один цикл
            float t = (f + phaseOffset) / (float)count * TotalSteps;
            float cycleT = t % TotalSteps; // текущая позиция в цикле 0..8

            // Плавная интерполяция между шагами
            int stepA = (int)Math.Floor(cycleT) % TotalSteps;
            int stepB = (stepA + 1) % TotalSteps;
            float frac = cycleT - (float)Math.Floor(cycleT);

            // Пик на шаге A и B
            int peakA = stepA; // шаг 0=R0, 1=R1, 2=R2, 3=R3, 4=R3, 5=R2, 6=R1, 7=R0
            int peakB = stepB;

            // Синусоидальное "дыхание" пика — пик не всегда 1.0, а пульсирует
            float breatheA = 0.7f + 0.3f * (float)Math.Sin(stepA * Math.PI / 3f);
            float breatheB = 0.7f + 0.3f * (float)Math.Sin(stepB * Math.PI / 3f);

            // Интерполяция пика между шагами
            float peakT = peakA + (peakB - peakA) * frac;
            // Нормализуем пик к 0..3 (туда-обратно)
            float normalizedPeak;
            if (peakT <= 3)
                normalizedPeak = peakT;
            else
                normalizedPeak = 6 - peakT; // обратно

            // Интерполяция дыхания
            float breathe = breatheA + (breatheB - breatheA) * frac;

            // Вычисляем интенсивности для каждого кольца
            for (int ring = 0; ring < 4; ring++)
            {
                // Расстояние от пика
                float dist = Math.Abs(ring - normalizedPeak);

                // Плавная формула: пик=1, дальше убывает
                float colorIntensity;
                float glowIntensity;

                if (dist < 0.5f)
                {
                    // Пиковое кольцо — полный цвет + белое свечение
                    colorIntensity = breathe;
                    glowIntensity = 0.3f + 0.2f * breathe;
                }
                else if (dist < 1.5f)
                {
                    // Следующее кольцо — 75% цвета, лёгкое свечение
                    colorIntensity = 0.75f * breathe;
                    glowIntensity = 0.1f * breathe;
                }
                else if (dist < 2.5f)
                {
                    // Дальнее кольцо — 50% цвета
                    colorIntensity = 0.5f * breathe;
                    glowIntensity = 0f;
                }
                else
                {
                    // Самое далёкое — 25% цвета
                    colorIntensity = 0.25f * breathe;
                    glowIntensity = 0f;
                }

                // Плавный fade для дальних колец
                if (dist > 3f)
                    colorIntensity *= Math.Max(0f, 1f - (dist - 3f) * 0.5f);

                ApplyRing(colors, ring, colorIntensity, glowIntensity, 255, 0, 0);
            }

            result.Add(colors.ToArray());
        }
        return result;
    }
}
