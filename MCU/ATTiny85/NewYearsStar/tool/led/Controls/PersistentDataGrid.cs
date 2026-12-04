using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace LedStarSimulator.Controls;

/// <summary>
/// DataGrid, который не сбрасывает SelectedIndex при потере фокуса.
/// </summary>
public class PersistentDataGrid : DataGrid
{
    private int _savedIndex = -1;

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        _savedIndex = SelectedIndex;
        base.OnLostKeyboardFocus(e);

        // Восстанавливаем выделение после завершения всех привязок
        if (_savedIndex >= 0 && SelectedIndex == -1)
        {
            Dispatcher.BeginInvoke(
                new Action(() =>
                {
                    if (SelectedIndex == -1 && ItemsSource is IEnumerable items)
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
                }),
                DispatcherPriority.Render);
        }
    }

    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        base.OnSelectionChanged(e);
        _savedIndex = SelectedIndex;
    }
}
