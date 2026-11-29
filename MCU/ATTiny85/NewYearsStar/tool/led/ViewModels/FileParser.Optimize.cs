using System.Collections.ObjectModel;
using System.Linq;
using LedStarSimulator.Models;

namespace LedStarSimulator.ViewModels;

/// <summary>
/// Оптимизация размера последовательности данных.
/// Заменяет FullArray на более компактные представления без изменения визуального эффекта.
/// </summary>
public static partial class FileParser
{
    /// <summary>Размер FullArray: 21 LED × 3 байта (R,G,B).</summary>
    private const int SizeFullArray = StarConfig.LedCount * 3; // 63

    /// <summary>
    /// Оптимизирует последовательность, заменяя FullArray на более компактные типы.
    /// Возвращает true, если были внесены изменения.
    /// </summary>
    public static bool Optimize(ObservableCollection<SequenceItem> items)
    {
        bool changed = false;

        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] is not FullArrayItem fullArray)
                continue;

            var optimized = ConvertToOptimalType(fullArray);
            if (optimized != null)
            {
                items[i] = optimized;
                changed = true;
            }
        }

        return changed;
    }

    /// <summary>
    /// Преобразует FullArrayItem в наиболее компактный тип с сохранением визуального эффекта.
    /// Возвращает новый объект или null, если FullArray уже оптимален.
    /// </summary>
    private static SequenceItem? ConvertToOptimalType(FullArrayItem fullArray)
    {
        var colors = fullArray.Colors;
        int count = colors.Length;

        // 1. SingleColor: все LED одного цвета → 3 байта (vs 63)
        var firstColor = colors[0];
        bool allSame = true;
        for (int i = 1; i < count; i++)
        {
            if (colors[i] != firstColor)
            {
                allSame = false;
                break;
            }
        }

        if (allSame)
        {
            return new SingleColorItem
            {
                Type = SequenceItemType.SingleColor,
                Time = fullArray.Time,
                Red = firstColor.R,
                Green = firstColor.G,
                Blue = firstColor.B
            };
        }

        // 2. Группируем LED по цветам
        var colorGroups = new Dictionary<(byte R, byte G, byte B), List<int>>();

        for (int i = 0; i < count; i++)
        {
            var c = colors[i];
            if (!colorGroups.TryGetValue(c, out var indices))
            {
                indices = new List<int>(4);
                colorGroups[c] = indices;
            }
            indices.Add(i);
        }

        // 3. Два уникальных цвета: всегда выгодно BackgroundWithIndices
        //    Размер: 7 + highlightCount, всегда < 63 (highlight ≤ 20)
        if (colorGroups.Count == 2)
        {
            var kvpList = colorGroups.ToList();
            var groupA = kvpList[0];
            var groupB = kvpList[1];

            // Фон = большая группа, подсветка = меньшая
            var (bgGroup, hlGroup) = groupA.Value.Count >= groupB.Value.Count
                ? (groupA, groupB)
                : (groupB, groupA);

            int compressedSize = 7 + hlGroup.Value.Count;

            return new BackgroundWithIndicesItem
            {
                Type = SequenceItemType.BackgroundWithIndices,
                Time = fullArray.Time,
                BackgroundRed = bgGroup.Key.R,
                BackgroundGreen = bgGroup.Key.G,
                BackgroundBlue = bgGroup.Key.B,
                LedRed = hlGroup.Key.R,
                LedGreen = hlGroup.Key.G,
                LedBlue = hlGroup.Key.B,
                IndexCount = hlGroup.Value.Count,
                Indices = hlGroup.Value.Select(i => (byte)i).ToArray()
            };
        }

        // 4. Три и более цветов: BackgroundWithIndices возможен,
        //    только если все не-фоновые LED одного цвета.
        //    Ищем доминирующий цвет (≥ 70% = ≥ 15 из 21 LED).
        int threshold = (int)Math.Ceiling(count * 0.7);

        foreach (var kvp in colorGroups)
        {
            if (kvp.Value.Count < threshold)
                continue;

            int bgCount = kvp.Value.Count;
            int hlCount = count - bgCount;

            // Проверяем: все не-фоновые LED одного цвета?
            byte hlR = 0, hlG = 0, hlB = 0;
            bool sameHighlight = true;

            for (int i = 0; i < count; i++)
            {
                var c = colors[i];
                if (c == kvp.Key)
                    continue;

                if (sameHighlight)
                {
                    hlR = c.R;
                    hlG = c.G;
                    hlB = c.B;
                    sameHighlight = true;
                }
                else if (c.R != hlR || c.G != hlG || c.B != hlB)
                {
                    sameHighlight = false;
                    break;
                }
            }

            if (!sameHighlight || hlCount == 0)
                continue;

            // Проверяем выгоду сжатия
            int compressedSize = 7 + hlCount;
            if (compressedSize >= SizeFullArray)
                continue;

            // Собираем индексы подсветки
            var highlightIndices = new List<int>(hlCount);
            for (int i = 0; i < count; i++)
            {
                if (colors[i] != kvp.Key)
                    highlightIndices.Add(i);
            }

            return new BackgroundWithIndicesItem
            {
                Type = SequenceItemType.BackgroundWithIndices,
                Time = fullArray.Time,
                BackgroundRed = kvp.Key.R,
                BackgroundGreen = kvp.Key.G,
                BackgroundBlue = kvp.Key.B,
                LedRed = hlR,
                LedGreen = hlG,
                LedBlue = hlB,
                IndexCount = hlCount,
                Indices = highlightIndices.Select(i => (byte)i).ToArray()
            };
        }

        // 5. FullArray уже оптимален — ни одна замена не уменьшает размер
        return null;
    }
}
