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
    /// Оптимизирует последовательность:
    /// 1. Сливают подряд идущие элементы с Time == 0 (подготовительные кадры).
    /// 2. Заменяет FullArray на более компактные типы.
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

        return changed;
    }

    /// <summary>
    /// Сливают подряд идущие элементы с Time == 0 в один элемент.
    /// Подготовительные кадры не отображаются визуально — важен только их итоговый результат.
    /// </summary>
    private static bool MergePreparatoryFrames(ObservableCollection<SequenceItem> items)
    {
        bool changed = false;
        int count = items.Count;

        for (int i = 0; i < count; i++)
        {
            if (items[i].Time != 0)
                continue;

            // Ищем конец последовательности Time == 0
            int j = i + 1;
            while (j < count && items[j].Time == 0)
                j++;

            // Если только один элемент — слияние не нужно
            if (j == i + 1)
                continue;

            // i..j-1 — подряд идущие элементы с Time == 0
            // Удаляем все кроме последнего (он задаёт итоговое состояние)
            for (int k = j - 2; k >= i; k--)
                items.RemoveAt(k);

            changed = true;
            i = -1; // Пересчитываем индекс после RemoveAt (i++ в цикле)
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
