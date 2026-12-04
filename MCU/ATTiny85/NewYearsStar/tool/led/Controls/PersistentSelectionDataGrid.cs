using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace LedStarSimulator.Controls;

/// <summary>
/// DataGrid с сохранением выделения строки при потере фокуса.
/// Выделение видно всегда — ControlTemplate определяется в XAML (PersistentSelectedRowStyle).
/// </summary>
public class PersistentSelectionDataGrid : DataGrid
{
    private object? _preservedSelectedItem;

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        _preservedSelectedItem = SelectedItem;
        base.OnLostKeyboardFocus(e);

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
