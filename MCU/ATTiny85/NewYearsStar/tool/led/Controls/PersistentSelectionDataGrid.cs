using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace LedStarSimulator.Controls;

/// <summary>
/// DataGrid с сохранением выделения строки при потере фокуса (как в Windows Explorer).
/// </summary>
public class PersistentSelectionDataGrid : DataGrid
{
    private object? _preservedSelectedItem;
    private int _preservedSelectedIndex = -1;

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        // Сохраняем текущее выделение до вызова базового метода
        _preservedSelectedItem = SelectedItem;
        _preservedSelectedIndex = SelectedIndex;

        base.OnLostKeyboardFocus(e);

        // Восстанавливаем выделение, если оно было сброшено
        if (_preservedSelectedItem != null && SelectedIndex == -1)
        {
            var items = ItemsSource as IEnumerable;
            if (items != null)
            {
                int index = 0;
                foreach (var item in items)
                {
                    if (item == _preservedSelectedItem)
                    {
                        SelectedIndex = index;
                        break;
                    }
                    index++;
                }
            }
        }
    }

    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        base.OnSelectionChanged(e);
        _preservedSelectedItem = SelectedItem;
    }
}
