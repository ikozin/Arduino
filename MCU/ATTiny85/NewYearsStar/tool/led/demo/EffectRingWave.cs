namespace LedStarDemo;

/// <summary>
/// Ring Wave (Кольцевая Волна)
/// Цветовая волна распространяется от центра к краям по кольцам светодиодов.
///
/// Структура колец:
///   Кольцо 0: [0]                    — центр
///   Кольцо 1: [1, 5, 9, 13, 17]     — 5 LED
///   Кольцо 2: [2, 4, 6, 8, 10, 12, 14, 16, 18, 20] — 10 LED
///   Кольцо 3: [3, 7, 11, 15, 19]    — 5 LED
///
/// Особенности:
///   - Плавная формула интенсивности: 1 - dist * fade
///   - Белое свечение на пиковом кольце (ореол)
///   - Синусоидальные переходы между шагами
///   - 8 уникальных шагов (пик R0→R3→R0)
/// </summary>
sealed class EffectRingWave : IEffect
{
    public string Name => "Ring Wave";
    public int DefaultFrames => 30;
    public short FrameDelayMs => 100;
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
        byte[]? previousFrame = null;
        const int MinDelta = 16;
        const int TotalSteps = 8;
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

            // Интерполяция позиции пика (0→3→0, симметрично)
            float peakT = stepA + (stepB - stepA) * frac;
            float normalizedPeak = peakT <= 3 ? peakT : 6 - peakT;

            // Синусоидальное "дыхание" — зависит от позиции пика, а не от шага
            // normalizedPeak: 0→3→0 (симметрично), breathe: 0.7→0.97→0.7
            float breathe = 0.7f + 0.3f * (float)Math.Sin(normalizedPeak * Math.PI / 3f);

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
                    // Пиковое кольцо — полный цвет + яркое свечение
                    colorIntensity = breathe;
                    glowIntensity = 0.4f + 0.15f * breathe;
                }
                else if (dist < 1.5f)
                {
                    // Следующее кольцо — 40% цвета, минимальное свечение
                    colorIntensity = 0.4f * breathe;
                    glowIntensity = 0.05f * breathe;
                }
                else if (dist < 2.5f)
                {
                    // Дальнее кольцо — 15% цвета
                    colorIntensity = 0.15f * breathe;
                    glowIntensity = 0f;
                }
                else
                {
                    // Самое далёкое — 5% цвета
                    colorIntensity = 0.05f * breathe;
                    glowIntensity = 0f;
                }

                // Плавное затухание для дальних колец
                if (dist > 3f)
                    colorIntensity *= Math.Max(0f, 1f - (dist - 3f) * 0.5f);

                ApplyRing(colors, ring, colorIntensity, glowIntensity, 255, 0, 0);
            }

            // Дельта-сжатие: пропустить кадр если изменение по любому каналу меньше 16
            if (previousFrame is not null)
            {
                bool hasSignificantChange = false;
                for (int i = 0; i < colors.Length; i++)
                {
                    int diff = Math.Abs(colors[i] - previousFrame[i]);
                    if (diff >= MinDelta)
                    {
                        hasSignificantChange = true;
                        break;
                    }
                }

                if (!hasSignificantChange)
                    continue;
            }

            result.Add(colors.ToArray());
            previousFrame = colors.ToArray();
        }
        return result;
    }
}
