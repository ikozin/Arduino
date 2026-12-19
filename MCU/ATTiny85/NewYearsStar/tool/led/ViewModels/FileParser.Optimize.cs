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
    /// <summary>
    /// Оптимизирует последовательность:
    /// 1. Сливают подряд идущие элементы с Time == 0 (подготовительные кадры).
    /// 2. Преобразует FullArray в более компактные типы.
    /// 3. Сливают соседние элементы с одинаковыми данными.
    /// Возвращает true, если были внесены изменения.
    /// </summary>
    public static bool Optimize(ObservableCollection<SequenceItem> items)
    {
        bool changed = false;

        // 1. Слияние подготовительных кадров (Time == 0)
        changed |= MergePreparatoryFrames(items);

        // 2. Оптимизация FullArray → компактные типы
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

        // 3. Слияние соседних элементов с одинаковыми данными
        changed |= MergeAdjacentItems(items);

        return changed;
    }

    /// <summary>
    /// Сливает подряд идущие элементы с Time == 0 в один элемент.
    /// Подготовительные кадры не отображаются визуально — важен только их итоговый результат.
    /// </summary>
    private static bool MergePreparatoryFrames(ObservableCollection<SequenceItem> items)
    {
        bool changed = false;
        int i = 0;

        while (i < items.Count)
        {
            if (items[i].Time != 0)
            {
                i++;
                continue;
            }

            // Ищем конец последовательности Time == 0
            int j = i + 1;
            while (j < items.Count && items[j].Time == 0)
                j++;

            // Если только один элемент — слияние не нужно
            if (j == i + 1)
            {
                i++;
                continue;
            }

            // i..j-1 — подряд идущие элементы с Time == 0
            // Удаляем все кроме последнего (он задаёт итоговое состояние)
            for (int k = j - 2; k >= i; k--)
                items.RemoveAt(k);

            changed = true;
            // i остаётся на месте — проверяем эту же позицию заново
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
        var groups = GroupColors(colors);

        // Поочерёдная попытка каждой стратегии — от простого к сложному
        return (SequenceItem?)TrySingleColor(fullArray, groups)
            ?? (SequenceItem?)TryTwoColors(fullArray, groups)
            ?? TryBackgroundWithIndices(fullArray, colors, groups);
    }

    // ──────────────────────────────────────────────
    // Стратегия 1: SingleColor — все LED одного цвета
    // ──────────────────────────────────────────────

    /// <summary>
    /// Проверяет, все ли LED одного цвета.
    /// Размер: 3 байта (vs 63).
    /// </summary>
    private static SingleColorItem? TrySingleColor(
        FullArrayItem fullArray,
        Dictionary<(byte R, byte G, byte B), List<int>> groups)
    {
        if (groups.Count != 1)
            return null;

        var color = groups.Keys.First();
        return new SingleColorItem
        {
            Type = SequenceItemType.SingleColor,
            Time = fullArray.Time,
            Red = color.R,
            Green = color.G,
            Blue = color.B
        };
    }

    // ──────────────────────────────────────────────
    // Стратегия 2: Два уникальных цвета → BackgroundWithIndices
    // ──────────────────────────────────────────────

    /// <summary>
    /// Ровно два цвета — всегда выгодно сжать.
    /// Размер: 7 + N_подсветки (всегда < 63, т.к. подсветка ≤ 20 LED).
    /// </summary>
    private static BackgroundWithIndicesItem? TryTwoColors(
        FullArrayItem fullArray,
        Dictionary<(byte R, byte G, byte B), List<int>> groups)
    {
        if (groups.Count != 2)
            return null;

        var enumerator = groups.GetEnumerator();
        enumerator.MoveNext();
        var groupA = enumerator.Current;
        enumerator.MoveNext();
        var groupB = enumerator.Current;

        // Фон = большая группа, подсветка = меньшая
        var (bgGroup, hlGroup) = groupA.Value.Count >= groupB.Value.Count
            ? (groupA, groupB)
            : (groupB, groupA);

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

    // ──────────────────────────────────────────────
    // Стратегия 3: 3+ цветов — доминирующий фон + один цвет подсветки
    // ──────────────────────────────────────────────

    /// <summary>
    /// Ищет доминирующий цвет (≥ 70% LED) и проверяет, что все остальные LED одного цвета.
    /// Размер: 7 + N_подсветки.
    /// </summary>
    private static BackgroundWithIndicesItem? TryBackgroundWithIndices(
        FullArrayItem fullArray,
        (byte R, byte G, byte B)[] colors,
        Dictionary<(byte R, byte G, byte B), List<int>> groups)
    {
        if (groups.Count < 3)
            return null;

        int count = colors.Length;
        int threshold = (int)Math.Ceiling(count * 0.7);

        // Используем уже сгруппированные данные — без повторного прохода по LED
        foreach (var bgGroup in groups)
        {
            int hlCount = count - bgGroup.Value.Count;
            if (hlCount == 0 || bgGroup.Value.Count < threshold)
                continue;

            // Проверяем: все не-фоновые группы = ровно одна?
            var hlGroups = groups.Where(g => g.Key != bgGroup.Key).ToList();
            if (hlGroups.Count != 1)
                continue; // 0 или 2+ не-фоновых групп — не подходит

            var hlGroup = hlGroups[0];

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

        return null;
    }

    // ──────────────────────────────────────────────
    // Вспомогательные методы
    // ──────────────────────────────────────────────

    /// <summary>
    /// Сливают соседние элементы с одинаковыми данными.
    /// SingleColor + SingleColor (один цвет) → один элемент.
    /// BackgroundWithIndices + BackgroundWithIndices (один фон) → один элемент.
    /// ColorWithIndices + ColorWithIndices (один цвет, индексы-подмножество) → один элемент.
    /// </summary>
    private static bool MergeAdjacentItems(ObservableCollection<SequenceItem> items)
    {
        bool changed = false;
        int i = 0;

        while (i < items.Count - 1)
        {
            var current = items[i];
            var next = items[i + 1];
            bool merged = false;

            // SingleColor + SingleColor (один цвет)
            if (current is SingleColorItem sc1 && next is SingleColorItem sc2 &&
                sc1.Red == sc2.Red && sc1.Green == sc2.Green && sc1.Blue == sc2.Blue)
            {
                items[i] = new SingleColorItem
                {
                    Type = SequenceItemType.SingleColor,
                    Time = (short)(sc1.Time + sc2.Time),
                    Red = sc2.Red,
                    Green = sc2.Green,
                    Blue = sc2.Blue
                };
                items.RemoveAt(i + 1);
                merged = true;
            }

            // BackgroundWithIndices + BackgroundWithIndices (один фон и один цвет LED, индексы-подмножество)
            if (!merged && current is BackgroundWithIndicesItem bw1 && next is BackgroundWithIndicesItem bw2 &&
                bw1.BackgroundRed == bw2.BackgroundRed &&
                bw1.BackgroundGreen == bw2.BackgroundGreen &&
                bw1.BackgroundBlue == bw2.BackgroundBlue &&
                bw1.LedRed == bw2.LedRed &&
                bw1.LedGreen == bw2.LedGreen &&
                bw1.LedBlue == bw2.LedBlue)
            {
                // Проверяем, что индексы первого — подмножество второго
                bool isSubset = bw1.Indices.All(idx => bw2.Indices.Any(jdx => jdx == idx));
                if (isSubset)
                {
                    // Индексы одинаковые — просто объединяем время
                    items[i] = new BackgroundWithIndicesItem
                    {
                        Type = SequenceItemType.BackgroundWithIndices,
                        Time = (short)(bw1.Time + bw2.Time),
                        BackgroundRed = bw2.BackgroundRed,
                        BackgroundGreen = bw2.BackgroundGreen,
                        BackgroundBlue = bw2.BackgroundBlue,
                        LedRed = bw2.LedRed,
                        LedGreen = bw2.LedGreen,
                        LedBlue = bw2.LedBlue,
                        IndexCount = bw2.IndexCount,
                        Indices = bw2.Indices
                    };
                    items.RemoveAt(i + 1);
                    merged = true;
                }
            }

            // ColorWithIndices + ColorWithIndices (один цвет, индексы-подмножество)
            if (!merged && current is ColorWithIndicesItem cw1 && next is ColorWithIndicesItem cw2 &&
                cw1.Red == cw2.Red && cw1.Green == cw2.Green && cw1.Blue == cw2.Blue)
            {
                // Проверяем, что индексы первого — подмножество второго
                bool isSubset = cw1.Indices.All(idx => cw2.Indices.Any(jdx => jdx == idx));
                if (isSubset)
                {
                    items[i] = new ColorWithIndicesItem
                    {
                        Type = SequenceItemType.ColorWithIndices,
                        Time = (short)(cw1.Time + cw2.Time),
                        Red = cw2.Red,
                        Green = cw2.Green,
                        Blue = cw2.Blue,
                        IndexCount = cw2.IndexCount,
                        Indices = cw2.Indices
                    };
                    items.RemoveAt(i + 1);
                    merged = true;
                }
            }

            if (merged)
            {
                changed = true;
                // Не увеличиваем i — проверяем эту же позицию заново
            }
            else
            {
                i++;
            }
        }

        return changed;
    }

    /// <summary>
    /// Группирует LED по цветам, возвращая словарь: цвет → список индексов.
    /// </summary>
    private static Dictionary<(byte R, byte G, byte B), List<int>> GroupColors(
        (byte R, byte G, byte B)[] colors)
    {
        var groups = new Dictionary<(byte, byte, byte), List<int>>();

        for (int i = 0; i < colors.Length; i++)
        {
            var c = colors[i];
            if (!groups.TryGetValue(c, out var indices))
            {
                indices = new List<int>(4);
                groups[c] = indices;
            }
            indices.Add(i);
        }

        return groups;
    }
}
