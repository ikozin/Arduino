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
/// Последовательность (11 шагов, зациклено):
///   Шаг 0:  все 1/2
///   Шаг 1:  R0=3/4, R1=1/2
///   Шаг 2:  R0=полный, R1=3/4, R2=1/2
///   Шаг 3:  R0=3/4, R1=полный, R2=3/4, R3=1/2
///   Шаг 4:  R0=1/2, R1=3/4, R2=полный, R3=3/4
///   Шаг 5:  R0=1/2, R1=1/2, R2=3/4, R3=полный
///   Шаг 6:  все 1/2
///   Шаг 7:  R0=3/4, R1=полный, R2=3/4, R3=1/2 (обратная волна, пик на R1)
///   Шаг 8:  R0=1/2, R1=3/4, R2=полный, R3=3/4 (пик на R2)
///   Шаг 9:  R0=1/2, R1=1/2, R2=3/4, R3=полный (пик на R3)
///   Шаг 10: все 1/2
/// </summary>
sealed class EffectRingWave : IEffect
{
    public string Name => "Ring Wave";
    public int DefaultFrames => 40;

    // Структура колец: индекс LED -> кольцо
    static readonly int[] LedRing = [0, 1, 2, 3, 2, 1, 2, 3, 2, 1, 2, 3, 2, 1, 2, 3, 2, 1, 2, 3, 2];

    /// <summary>
    /// Применяет интенсивность к LED указанного кольца.
    /// </summary>
    static void ApplyRing(byte[] colors, int ring, float intensity, byte r, byte g, byte b)
    {
        for (int led = 0; led < Program.LedCount; led++)
        {
            if (LedRing[led] == ring)
            {
                Program.SetLed(colors, led,
                    (byte)(r * intensity),
                    (byte)(g * intensity),
                    (byte)(b * intensity));
            }
        }
    }

    /// <summary>
    /// Вычисляет интенсивности колец для данного шага анимации.
    /// </summary>
    static float[] GetStepIntensities(int step, byte r, byte g, byte b)
    {
        var intensities = new float[4];

        switch (step % 11)
        {
            case 0: // все 1/2
                for (int i = 0; i < 4; i++) intensities[i] = 0.5f;
                break;

            case 1: // R0=3/4, R1=1/2
                intensities[0] = 0.75f; intensities[1] = 0.5f;
                break;

            case 2: // R0=полный, R1=3/4, R2=1/2
                intensities[0] = 1f; intensities[1] = 0.75f; intensities[2] = 0.5f;
                break;

            case 3: // R0=3/4, R1=полный, R2=3/4, R3=1/2
                intensities[0] = 0.75f; intensities[1] = 1f; intensities[2] = 0.75f; intensities[3] = 0.5f;
                break;

            case 4: // R0=1/2, R1=3/4, R2=полный, R3=3/4
                intensities[0] = 0.5f; intensities[1] = 0.75f; intensities[2] = 1f; intensities[3] = 0.75f;
                break;

            case 5: // R0=1/2, R1=1/2, R2=3/4, R3=полный
                intensities[0] = 0.5f; intensities[1] = 0.5f; intensities[2] = 0.75f; intensities[3] = 1f;
                break;

            case 6: // все 1/2
                for (int i = 0; i < 4; i++) intensities[i] = 0.5f;
                break;

            case 7: // R0=3/4, R1=полный, R2=3/4, R3=1/2 (обратная, пик на R1)
                intensities[0] = 0.75f; intensities[1] = 1f; intensities[2] = 0.75f; intensities[3] = 0.5f;
                break;

            case 8: // R0=1/2, R1=3/4, R2=полный, R3=3/4 (пик на R2)
                intensities[0] = 0.5f; intensities[1] = 0.75f; intensities[2] = 1f; intensities[3] = 0.75f;
                break;

            case 9: // R0=1/2, R1=1/2, R2=3/4, R3=полный (пик на R3)
                intensities[0] = 0.5f; intensities[1] = 0.5f; intensities[2] = 0.75f; intensities[3] = 1f;
                break;

            case 10: // все 1/2
                for (int i = 0; i < 4; i++) intensities[i] = 0.5f;
                break;
        }

        return intensities;
    }

    public List<byte[]> Generate(int count)
    {
        var result = new List<byte[]>();
        var colors = new byte[Program.LedCount * 3];

        // 11 уникальных шагов анимации
        const int TotalSteps = 11;
        int framesPerStep = Math.Max(1, count / TotalSteps);

        for (int f = 0; f < count; f++)
        {
            Array.Fill(colors, (byte)0);

            int step = f / framesPerStep;
            int repeatInStep = f % framesPerStep;
            float smooth = framesPerStep > 1 ? repeatInStep / (float)(framesPerStep - 1) : 1f;

            int currentStep = step % TotalSteps;
            int nextStep = (currentStep + 1) % TotalSteps;

            var current = GetStepIntensities(currentStep, 255, 0, 0);
            var next = GetStepIntensities(nextStep, 255, 0, 0);

            for (int ring = 0; ring < 4; ring++)
            {
                float intensity = current[ring] + (next[ring] - current[ring]) * smooth;
                intensity = Math.Clamp(intensity, 0f, 1f);
                ApplyRing(colors, ring, intensity, 255, 0, 0);
            }

            result.Add(colors.ToArray());
        }
        return result;
    }
}
