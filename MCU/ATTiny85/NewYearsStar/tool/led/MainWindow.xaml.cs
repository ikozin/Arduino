using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LedStarSimulator.ViewModels;
using LedStarSimulator.Views;
using LedStarSimulator.Models;

namespace LedStarSimulator;

/// <summary>
/// Interaction logic for MainWindow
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

    // При клике на строку — обновляем SelectedSequenceItem (привязка TwoWay уже работает)
    // SelectionChanged нужен только для синхронизации при программном изменении
    private void SequenceDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Ничего не делаем — SelectedSequenceItem управляется через привязку
    }

    private void SequenceDataGrid_Loaded(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("DataGrid Loaded");
        // DataGrid отрисован — подписываемся на добавление элементов
        _viewModel.SequenceItems.CollectionChanged += OnSequenceItemsChanged;
    }

    private void OnSequenceItemsChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        MessageBox.Show($"CollectionChanged: Action={e.Action}, Count={e.NewItems?.Count ?? 0}, SelectedItem={_viewModel.SelectedSequenceItem?.GetType().Name ?? "null"}, ItemsCount={_viewModel.SequenceItems.Count}");
        if (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Add &&
            e.NewItems != null && e.NewItems.Count > 0 &&
            _viewModel.SelectedSequenceItem == null)
        {
            // При добавлении элементов выделяем первый
            _viewModel.SelectedSequenceItem = _viewModel.SequenceItems[0];
            MessageBox.Show($"Set SelectedSequenceItem to: {_viewModel.SequenceItems[0].GetType().Name}");
            
            // Устанавливаем SelectedIndex напрямую
            SequenceDataGrid.Dispatcher.BeginInvoke(
                new System.Action(() =>
                {
                    MessageBox.Show($"Setting SelectedIndex to 0, Items.Count={SequenceDataGrid.Items.Count}");
                    SequenceDataGrid.SelectedIndex = 0;
                    MessageBox.Show($"SelectedIndex is now: {SequenceDataGrid.SelectedIndex}");
                }),
                System.Windows.Threading.DispatcherPriority.Render);
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _viewModel.SequenceItems.CollectionChanged -= OnSequenceItemsChanged;
        _viewModel.PropertyChanged -= _viewModelPropertyChanged;
        _starRenderer.ClearCache();
        base.OnClosed(e);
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
}
