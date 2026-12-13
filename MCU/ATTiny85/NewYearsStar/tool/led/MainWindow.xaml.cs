using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using LedStarSimulator.ViewModels;
using LedStarSimulator.Views;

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
            if (e.PropertyName == nameof(LedStarViewModel.SelectedSequenceItem) && _viewModel.IsAnimationRunning)
            {
                var item = _viewModel.SelectedSequenceItem;
                if (item is not null)
                {
                    SequenceDataGrid.ScrollIntoView(item);
                    SequenceDataGrid.UpdateLayout();
                }
            }
        };
        _viewModel.PropertyChanged += _viewModelPropertyChanged;
    }

    private void OnLedSelected(int index)
    {
        _viewModel.Star.SelectedLedIndex = index;
    }

    private void OnSelectedLedIndexChanged(object? sender, int index)
    {
        _starRenderer.UpdateColors(_viewModel.Star.LedColors, index);
    }

    private void OnStarChanged(object? sender, EventArgs e)
    {
        _starRenderer.UpdateColors(_viewModel.Star.LedColors, _viewModel.Star.SelectedLedIndex);
    }

    protected override void OnClosed(EventArgs e)
    {
        _viewModel.PropertyChanged -= _viewModelPropertyChanged;
        _starRenderer.ClearCache();
        base.OnClosed(e);
    }
}
