using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using LedStarSimulator.Models;
using Microsoft.Win32;

namespace LedStarSimulator.ViewModels;

/// <summary>
/// ViewModel для LED Star Simulator.
/// Связывает модель с представлением через INotifyPropertyChanged и ICommand.
/// </summary>
public class LedStarViewModel : INotifyPropertyChanged
{
    private readonly LedStarModel _star;
    private bool _isAnimating;
    private SequenceItem? _selectedSequenceItem;
    private CancellationTokenSource? _allCts;

    public LedStarViewModel()
    {
        _star = new LedStarModel();

        // Команда открытия файла
        OpenFileCommand = new RelayCommand(_ => OpenFile());

        // Команды анимации
        ExecuteCommand = new AsyncRelayCommand(ExecuteSelectedAsync, () => SelectedSequenceItem is not null);
        ExecuteAllCommand = new AsyncRelayCommand(ExecuteAllAsync, () => SequenceItems.Count > 0);

        // Команда оптимизации
        OptimizeCommand = new RelayCommand(_ => OptimizeSequence());

        // Команда остановки
        StopCommand = new RelayCommand(_ => _allCts?.Cancel(), _ => IsAnimationRunning);

        // Команда очистки
        ClearCommand = new RelayCommand(_ => ClearSequence(), _ => SequenceItems.Count > 0 && IsAnimationNotRunning);
    }

    // ===== INotifyPropertyChanged =====
    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    // ===== HEX-значение =====

    // ===== Выбор LED =====

    // ===== Кисть предпросмотра цвета =====

    /// <summary>Флаг выполнения анимации (блокирует команды).</summary>
    public bool IsAnimationRunning
    {
        get => _isAnimating;
        private set
        {
            if (SetProperty(ref _isAnimating, value))
            {
                OnPropertyChanged(nameof(IsAnimationNotRunning));
            }
        }
    }

    /// <summary>UI разблокирован (обратное значение IsAnimationRunning).</summary>
    public bool IsAnimationNotRunning => !_isAnimating;

    /// <summary>Кисть предпросмотра цвета, замороженная для потокобезопасности.</summary>

    // ===== Команды =====

    /// <summary>Открытие и загрузка .bin файла.</summary>
    public ICommand OpenFileCommand { get; }

    /// <summary>Анимация выбранного элемента последовательности.</summary>
    public ICommand ExecuteCommand { get; }

    /// <summary>Последовательная анимация всех элементов.</summary>
    public ICommand ExecuteAllCommand { get; }

    /// <summary>Оптимизация загруженной последовательности.</summary>
    public ICommand OptimizeCommand { get; }

    /// <summary>Очистка всех данных.</summary>
    public ICommand ClearCommand { get; }

    /// <summary>Отменяет текущую анимацию "Выполнить всё".</summary>
    public ICommand StopCommand { get; }

    // ===== Модель =====

    /// <summary>Доступ к внутренней модели звезды для рендеринга.</summary>
    internal LedStarModel Star => _star;

    // ===== Данные последовательности =====
    private readonly ObservableCollection<SequenceItem> _sequenceItems = new();

    /// <summary>Коллекция элементов последовательности для DataGrid.</summary>
    public ObservableCollection<SequenceItem> SequenceItems => _sequenceItems;

    /// <summary>Имя загруженного файла.</summary>
    public string CurrentFileName { get; private set; } = string.Empty;

    /// <summary>Выбранный элемент последовательности в DataGrid.</summary>
    public SequenceItem? SelectedSequenceItem
    {
        get => _selectedSequenceItem;
        set => SetProperty(ref _selectedSequenceItem, value);
    }

    // ===== Применение цвета =====

    private void SetColor(int r, int g, int b)
    {
        _star.Red = r;
        _star.Green = g;
        _star.Blue = b;
        _star.SetAllColors((byte)r, (byte)g, (byte)b);
    }

    // ===== Парсинг HEX =====

    // ===== Загрузка файлов =====

    private void OpenFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Открыть файл данных",
            Filter = "Файлы данных (*.bin)|*.bin|Все файлы|*.*",
            DefaultExt = ".bin"
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            var fileName = dialog.FileName;
            SelectedSequenceItem = null;

            var parsedItems = FileParser.Parse(fileName);
            foreach (var item in parsedItems)
            {
                _sequenceItems.Add(item);
            }
            CurrentFileName = Path.GetFileName(fileName);

            // Выделить первую строку при загрузке
            if (_sequenceItems.Count > 0)
            {
                SelectedSequenceItem = _sequenceItems[0];
            }
        }
        catch (Exception ex)
        {
            _sequenceItems.Clear();
            SelectedSequenceItem = null;
            CurrentFileName = string.Empty;
            ShowError(string.Format(ErrorMessages.FileLoadError, ex.Message), ErrorMessages.FileLoadErrorTitle);
        }
    }

    // ===== Очистка =====

    /// <summary>Очищает загруженную последовательность.</summary>
    private void ClearSequence()
    {
        _sequenceItems.Clear();
        SelectedSequenceItem = null;
        CurrentFileName = string.Empty;
    }

    /// <summary>Показывает окно ошибки.</summary>
    private void ShowError(string message, string title = "Ошибка")
    {
        System.Windows.MessageBox.Show(message, title,
            System.Windows.MessageBoxButton.OK,
            System.Windows.MessageBoxImage.Error);
    }

    // ===== Анимация =====

    /// <summary>Выполнить анимацию выбранного элемента.</summary>
    private async Task ExecuteSelectedAsync()
    {
        if (SelectedSequenceItem is null)
            return;

        IsAnimationRunning = true;
        try
        {
            await ExecuteItemAsync(SelectedSequenceItem);
        }
        catch (Exception ex)
        {
            ShowError($"Ошибка анимации:\n{ex.Message}");
        }
        finally
        {
            IsAnimationRunning = false;
        }

        // Выделить следующую строку (после сброса IsAnimationRunning для скролла)
        int idx = _sequenceItems.IndexOf(SelectedSequenceItem);
        if (idx >= 0 && idx < _sequenceItems.Count - 1)
        {
            SelectedSequenceItem = _sequenceItems[idx + 1];
        }
    }

    /// <summary>Выполнить анимацию всех элементов последовательности.</summary>
    private async Task ExecuteAllAsync()
    {
        if (_sequenceItems.Count == 0)
            return;

        int startIndex = 0;

        if (SelectedSequenceItem is { } selected)
        {
            int idx = _sequenceItems.IndexOf(selected);
            if (idx >= 0)
                startIndex = idx;
        }

        _allCts = new CancellationTokenSource();
        var cts = _allCts;
        IsAnimationRunning = true;
        try
        {
            for (int i = startIndex; i < _sequenceItems.Count; i++)
            {
                // Проверяем отмену
                if (cts.Token.IsCancellationRequested)
                    return;

                SelectedSequenceItem = _sequenceItems[i];
                await ExecuteItemAsync(_sequenceItems[i]);
            }
        }
        catch (OperationCanceledException)
        {
            // Остановка по кнопке — не показываем ошибку
        }
        catch (Exception ex)
        {
            ShowError($"Ошибка анимации:\n{ex.Message}");
        }
        finally
        {
            _allCts?.Dispose();
            _allCts = null;
            IsAnimationRunning = false;
        }
    }

    /// <summary>Выполнить один элемент анимации с задержкой.</summary>
    private async Task ExecuteItemAsync(SequenceItem item)
    {
        switch (item)
        {
            case SingleColorItem singleColor:
                ExecuteSingleColor(singleColor);
                break;
            case ColorWithIndicesItem colorWithIndices:
                ExecuteColorWithIndices(colorWithIndices);
                break;
            case FullArrayItem fullArray:
                ExecuteFullArray(fullArray);
                break;
            case BackgroundWithIndicesItem backgroundWithIndices:
                ExecuteBackgroundWithIndices(backgroundWithIndices);
                break;
        }

        if (item.Time > 0)
            await Task.Delay(item.Time);
    }

    /// <summary>Выполняет одиночный цвет.</summary>
    private void ExecuteSingleColor(SingleColorItem item)
    {
        _star.AllLedsMode = true;
        _star.SetAllColors((byte)item.Red, (byte)item.Green, (byte)item.Blue);
    }

    /// <summary>Выполняет цвет с массивом индексов.</summary>
    private void ExecuteColorWithIndices(ColorWithIndicesItem item)
    {
        var color = Color.FromRgb(item.Red, item.Green, item.Blue);
        for (int i = 0; i < item.Indices.Length; i++)
        {
            _star.SetLedColor(item.Indices[i], color);
        }
        _star.FireChanged();
    }

    /// <summary>Выполняет полный массив.</summary>
    private void ExecuteFullArray(FullArrayItem item)
    {
        for (int i = 0; i < item.Colors.Length; i++)
        {
            var c = item.Colors[i];
            _star.SetLedColor(i, Color.FromRgb(c.R, c.G, c.B));
        }
        _star.FireChanged();
    }

    /// <summary>Выполняет цвет фона + цвет LED с массивом индексов.</summary>
    private void ExecuteBackgroundWithIndices(BackgroundWithIndicesItem item)
    {
        var bg = Color.FromRgb(item.BackgroundRed, item.BackgroundGreen, item.BackgroundBlue);
        var led = Color.FromRgb(item.LedRed, item.LedGreen, item.LedBlue);

        for (int i = 0; i < _star.Count; i++)
            _star.SetLedColor(i, bg);

        for (int i = 0; i < item.Indices.Length; i++)
        {
            _star.SetLedColor(item.Indices[i], led);
        }
        _star.FireChanged();
    }

    // ===== Оптимизация =====

    /// <summary>
    /// Оптимизирует загруженную последовательность, заменяя FullArray на более компактные типы.
    /// </summary>
    private void OptimizeSequence()
    {
        if (SequenceItems.Count == 0)
            return;

        bool optimized = FileParser.Optimize(SequenceItems);

        if (optimized)
        {
            var saveDialog = new SaveFileDialog
            {
                Title = "Сохранить оптимизированный файл",
                Filter = "Файлы данных (*.bin)|*.bin|Все файлы|*.*",
                DefaultExt = ".bin",
                FileName = string.IsNullOrEmpty(CurrentFileName)
                    ? "optimized.bin"
                    : Path.GetFileNameWithoutExtension(CurrentFileName) + "_optimized.bin"
            };

            if (saveDialog.ShowDialog() != true) return;

            try
            {
                SaveSequence(saveDialog.FileName);
                System.Windows.MessageBox.Show(
                    $"Файл сохранён:\n{saveDialog.FileName}",
                    "Оптимизация",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка сохранения:\n{ex.Message}");
                return;
            }
        }
        else
        {
            System.Windows.MessageBox.Show(
                "Оптимизация не требуется. Данные уже минимального размера.",
                "Обработка завершена",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Information);
        }
    }

    /// <summary>
    /// Сохраняет последовательность в бинарный файл.
    /// </summary>
    private void SaveSequence(string filePath)
    {
        using var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write);
        using var bw = new BinaryWriter(fs);

        foreach (var item in _sequenceItems)
        {
            WriteItem(bw, item);
        }

        bw.Write((byte)0xFF); // End marker
    }

    /// <summary>
    /// Записывает один элемент последовательности в бинарный формат.
    /// </summary>
    private static void WriteItem(BinaryWriter bw, SequenceItem item)
    {
        byte typeByte = (byte)(item.Type + 0x80); // Has time flag
        bw.Write(typeByte);

        // Time as little-endian int16
        bw.Write((byte)(item.Time & 0xFF));
        bw.Write((byte)((item.Time >> 8) & 0xFF));

        switch (item)
        {
            case SingleColorItem singleColor:
                bw.Write(singleColor.Red);
                bw.Write(singleColor.Green);
                bw.Write(singleColor.Blue);
                break;

            case ColorWithIndicesItem colorWithIndices:
                bw.Write(colorWithIndices.Red);
                bw.Write(colorWithIndices.Green);
                bw.Write(colorWithIndices.Blue);
                bw.Write((byte)colorWithIndices.IndexCount);
                for (int i = 0; i < colorWithIndices.IndexCount; i++)
                    bw.Write(colorWithIndices.Indices[i]);
                break;

            case FullArrayItem fullArray:
                for (int i = 0; i < fullArray.Colors.Length; i++)
                {
                    bw.Write(fullArray.Colors[i].R);
                    bw.Write(fullArray.Colors[i].G);
                    bw.Write(fullArray.Colors[i].B);
                }
                break;

            case BackgroundWithIndicesItem backgroundWithIndices:
                bw.Write(backgroundWithIndices.BackgroundRed);
                bw.Write(backgroundWithIndices.BackgroundGreen);
                bw.Write(backgroundWithIndices.BackgroundBlue);
                bw.Write(backgroundWithIndices.LedRed);
                bw.Write(backgroundWithIndices.LedGreen);
                bw.Write(backgroundWithIndices.LedBlue);
                bw.Write((byte)backgroundWithIndices.IndexCount);
                for (int i = 0; i < backgroundWithIndices.IndexCount; i++)
                    bw.Write(backgroundWithIndices.Indices[i]);
                break;
        }
    }
}
