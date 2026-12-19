namespace LedStarDemo;

/// <summary>
/// Базовый класс для эффектов, использующих заполнение фона и подсветку индексов.
/// </summary>
internal class EffectArrays
{
    /// <summary>
    /// Генерирует кадры: каждый кадр — фон + подсветка одного набора индексов.
    /// </summary>
    public List<byte[]> Generate(int count, int[][] arrays, LedColor back, LedColor front)
    {
        var result = new List<byte[]>(count * arrays.Length);
        var colors = new byte[Program.LedCount * 3];

        for (int n = 0; n < count; n++)
        {
            foreach (int[] indices in arrays)
            {
                SetBackground(colors, back);
                SetIndices(colors, indices, front);
                result.Add(colors.ToArray());
            }
        }
        return result;
    }

    public List<byte[]> Generate(int count, int[][] arrays, LedColor back, LedColor[] front)
    {
        var result = new List<byte[]>(count * arrays.Length * front.Length);
        var colors = new byte[Program.LedCount * 3];

        for (int n = 0; n < count; n++)
        {
            foreach (int[] indices in arrays)
            {
                foreach (LedColor frontColor in front)
                {
                    SetBackground(colors, back);
                    SetIndices(colors, indices, frontColor);
                    result.Add(colors.ToArray());
                }
            }
        }
        return result;
    }


    /// <summary>Заполняет весь буфер фоновым цветом.</summary>
    static void SetBackground(byte[] colors, LedColor back)
    {
        for (int i = 0; i < colors.Length; i += 3)
        {
            colors[i] = back.R;
            colors[i + 1] = back.G;
            colors[i + 2] = back.B;
        }
    }

    /// <summary>Устанавливает цвет светодиодов по индексам.</summary>
    static void SetIndices(byte[] colors, int[] indices, LedColor front)
    {
        for (int i = 0; i < indices.Length; i++)
        {
            int idx = indices[i] * 3;
            colors[idx] = front.R;
            colors[idx + 1] = front.G;
            colors[idx + 2] = front.B;
        }
    }
}
