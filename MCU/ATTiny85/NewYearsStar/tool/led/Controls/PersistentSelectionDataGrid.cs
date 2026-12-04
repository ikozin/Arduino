using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace LedStarSimulator.Controls;

/// <summary>
/// DataGrid с сохранением выделения строки при потере фокуса.
/// Выделение видно всегда — в стиле Windows.
/// </summary>
public class PersistentSelectionDataGrid : DataGrid
{
    private object? _preservedSelectedItem;

    public PersistentSelectionDataGrid()
    {
        LoadingRow += OnLoadingRow;
    }

    private void OnLoadingRow(object? sender, DataGridRowEventArgs e)
    {
        var highlightBrush = SystemColors.HighlightBrush;
        var highlightTextBrush = SystemColors.HighlightTextBrush;
        var windowBrush = SystemColors.WindowBrush;
        var windowTextBrush = SystemColors.WindowTextBrush;

        e.Row.SetBinding(BackgroundProperty, new Binding("IsSelected")
        {
            Converter = new SelectedToBrushConverter(highlightBrush, windowBrush),
            Source = e.Row
        });

        e.Row.SetBinding(ForegroundProperty, new Binding("IsSelected")
        {
            Converter = new SelectedToBrushConverter(highlightTextBrush, windowTextBrush),
            Source = e.Row
        });
    }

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

    private class SelectedToBrushConverter : IValueConverter
    {
        private readonly Brush _selectedBrush;
        private readonly Brush _unselectedBrush;

        public SelectedToBrushConverter(Brush selectedBrush, Brush unselectedBrush)
        {
            _selectedBrush = selectedBrush;
            _unselectedBrush = unselectedBrush;
        }

        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            return value is true ? _selectedBrush : _unselectedBrush;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
