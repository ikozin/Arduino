using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LedStarSimulator.ViewModels;
using LedStarSimulator.Views;
using LedStarSimulator.Models;

namespace LedStarSimulator;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly LedStarViewModel _viewModel;
    private readonly StarRenderer _starRenderer;

    private readonly PropertyChangedEventHandler _viewModelPropertyChanged;

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new LedStarViewModel();
        DataContext = _viewModel;

        // Initialize star renderer
        _starRenderer = new StarRenderer(StarCanvas, _viewModel.Star.Count);
        _starRenderer.LedSelected += OnLedSelected;
        _viewModel.Star.Changed += OnStarChanged;
        _viewModel.Star.SelectedLedIndexChanged += OnSelectedLedIndexChanged;

        // Прокрутка выполняемой строки в DataGrid
        _viewModelPropertyChanged = (sender, e) =>
        {
            if (e.PropertyName == nameof(LedStarViewModel.ExecutingItemIndex))
            {
                var index = _viewModel.ExecutingItemIndex;
                if (index >= 0 && index < _viewModel.SequenceItems.Count)
                {
                    SequenceDataGrid.ScrollIntoView(_viewModel.SequenceItems[index]);
                    SequenceDataGrid.UpdateLayout();
                }
            }
        };
        _viewModel.PropertyChanged += _viewModelPropertyChanged;
    }

    private void OnLedSelected(int index)
    {
        _viewModel.SelectedLedIndex = index;
    }

    private void OnSelectedLedIndexChanged(object? sender, int index)
    {
        _starRenderer.UpdateColors(_viewModel.Star.LedColors, index);
    }

    private void OnStarChanged(object? sender, EventArgs e)
    {
        _starRenderer.UpdateColors(_viewModel.Star.LedColors, _viewModel.SelectedLedIndex);
    }

    private void SequenceDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Обновляем SelectedSequenceIndex только при добавлении выделения (не при сбросе)
        if (e.AddedItems.Count > 0 && e.RemovedItems.Count == 0)
        {
            if (e.AddedItems[0] is SequenceItem item)
            {
                var index = _viewModel.SequenceItems.IndexOf(item);
                if (index >= 0)
                {
                    _viewModel.SelectedSequenceIndex = index;
                }
            }
        }
        else if (e.RemovedItems.Count > 0 && e.AddedItems.Count == 0)
        {
            // Выделение сброшено — восстанавливаем на последнем выбранном элементе
            if (_viewModel.SelectedSequenceIndex >= 0 && _viewModel.SequenceItems.Count > 0)
            {
                SequenceDataGrid.SelectedIndex = _viewModel.SelectedSequenceIndex;
            }
        }
    }

    // ===== HEX Input Validation =====

    private void HexValue_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        var tb = (TextBox)sender;
        e.Handled = !HexValidator.CanAcceptInput(tb.Text, e.Text[0]);
    }

    private void HexValue_PreviewMouseUp(object sender, MouseButtonEventArgs e)
    {
        var tb = (TextBox)sender;
        var text = tb.Text.Trim();

        if (!HexValidator.IsValid(text))
        {
            _viewModel.HexValue = HexValidator.FormatHex((byte)_viewModel.Star.Red, (byte)_viewModel.Star.Green, (byte)_viewModel.Star.Blue);
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _viewModel.PropertyChanged -= _viewModelPropertyChanged;
        _starRenderer.ClearCache();
        base.OnClosed(e);
    }
}
