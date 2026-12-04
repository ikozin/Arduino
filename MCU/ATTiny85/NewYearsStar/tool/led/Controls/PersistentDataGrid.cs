using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace LedStarSimulator.Controls;

/// <summary>
/// DataGrid, который не сбрасывает SelectedIndex при потере фокуса.
/// Это стандартное поведение WPF — при потере фокуса DataGrid сбрасывает выделение.
/// Мы переопределяем это, сохраняя SelectedItem/SelectedIndex.
/// </summary>
public class PersistentDataGrid : DataGrid
{
    private object? _savedItem;
    private int _savedIndex = -1;

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        // Сохраняем выделение ДО вызова базового метода
        _savedItem = SelectedItem;
        _savedIndex = SelectedIndex;

        base.OnLostKeyboardFocus(e);

        // Восстанавливаем выделение ПОСЛЕ вызова базового метода
        if (_savedIndex >= 0 && SelectedIndex == -1)
        {
            var items = ItemsSource as IEnumerable;
            if (items != null)
            {
                int idx = 0;
                foreach (var item in items)
                {
                    if (idx == _savedIndex)
                    {
                        SelectedIndex = _savedIndex;
                        break;
                    }
                    idx++;
                }
            }
        }
    }

    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        base.OnSelectionChanged(e);
        // Обновляем сохранённое значение при явном изменении выбора
        _savedItem = SelectedItem;
        _savedIndex = SelectedIndex;
    }
}
