using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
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
    private int _red;
    private int _green;
    private int _blue;
    private string _hexValue;
    private int _selectedLedIndex;

    public LedStarViewModel()
    {
        _star = new LedStarModel();
        _red = _star.Red;
        _green = _star.Green;
        _blue = _star.Blue;
        _selectedLedIndex = _star.SelectedLedIndex;
        _allLedsMode = _star.AllLedsMode;
        _hexValue = HexValidator.FormatHex((byte)_red, (byte)_green, (byte)_blue);

        // Быстрые команды цветов
        SetRedCommand = new RelayCommand(_ => SetColor(255, 0, 0));
        SetGreenCommand = new RelayCommand(_ => SetColor(0, 255, 0));
        SetBlueCommand = new RelayCommand(_ => SetColor(0, 0, 255));
        SetWhiteCommand = new RelayCommand(_ => SetColor(255, 255, 255));
        SetBlackCommand = new RelayCommand(_ => SetColor(0, 0, 0));
        SetYellowCommand = new RelayCommand(_ => SetColor(255, 255, 0));
        SetCyanCommand = new RelayCommand(_ => SetColor(0, 255, 255));
        SetPinkCommand = new RelayCommand(_ => SetColor(255, 0, 255));

        // Команда открытия файла
        OpenFileCommand = new RelayCommand(_ => OpenFile());

        // Команды анимации
        ExecuteCommand = new AsyncRelayCommand(ExecuteSelectedAsync, () => _selectedSequenceIndex >= 0);
        ExecuteAllCommand = new AsyncRelayCommand(ExecuteAllAsync, () => SequenceItems.Count > 0);

        // Команда оптимизации
        OptimizeCommand = new RelayCommand(_ => OptimizeSequence());

        // Команда остановки
        StopCommand = new RelayCommand(_ => _allCts?.Cancel(), _ => IsAnimationRunning);

        // Команда очистки
        ClearCommand = new RelayCommand(_ => ClearSequence(), _ => SequenceItems.Count > 0 && IsAnimationNotRunning);
    }

    // ===== Кисть предпросмотра цвета =====

    /// <summary>Кисть для границы предпросмотра цвета, замороженная для потокобезопасности.</summary>
    public SolidColorBrush ColorPreviewBrush => _colorPreviewBrush;

    private void InvalidateColorBrush()
    {
        _colorPreviewBrush.Freeze();
        _colorPreviewBrush = CreateColorBrush();
    }

    private static SolidColorBrush CreateColorBrush()
    {
        var brush = new SolidColorBrush(Color.FromRgb(255, 200, 50));
        brush.Freeze();
        return brush;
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

    // ===== Свойства цвета =====

    /// <summary>Красный компонент (0-255).</summary>
    public int Red
    {
        get => _red;
        set => SetColorComponent(ref _red, value, (r, g, b) => _star.Red = r);
    }

    /// <summary>Зелёный компонент (0-255).</summary>
    public int Green
    {
        get => _green;
        set => SetColorComponent(ref _green, value, (r, g, b) => _star.Green = g);
    }

    /// <summary>Синий компонент (0-255).</summary>
    public int Blue
    {
        get => _blue;
        set => SetColorComponent(ref _blue, value, (r, g, b) => _star.Blue = b);
    }

    private void SetColorComponent(ref int field, int value, Action<int, int, int> setToStar)
    {
        if (SetProperty(ref field, value))
        {
            setToStar(_red, _green, _blue);
            UpdateHexFromModel();
            InvalidateColorBrush();
            OnPropertyChanged(nameof(ColorPreviewBrush));
        }
    }

    // ===== HEX-значение =====

    /// <summary>Цвет в HEX-формате (например, "#FFCC32").</summary>
    public string HexValue
    {
        get => _hexValue;
        set
        {
            if (SetProperty(ref _hexValue, value))
            {
                ParseHexValue(value);
            }
        }
    }

    // ===== Выбор LED =====

    /// <summary>Доступные индексы LED для привязки ComboBox.</summary>
    public IEnumerable<int> LedIndices { get; } = Enumerable.Range(0, StarConfig.LedCount);

    /// <summary>Индекс выбранного LED (0-20).</summary>
    public int SelectedLedIndex
    {
        get => _selectedLedIndex;
        set
        {
            if (SetProperty(ref _selectedLedIndex, value))
            {
                _star.SelectedLedIndex = value;
                UpdateSelectedLedColor();
            }
        }
    }

    public bool AllLedsMode
    {
        get => _allLedsMode;
        set
        {
            if (SetProperty(ref _allLedsMode, value))
            {
                _star.AllLedsMode = value;
                // Синхронизировать значения цвета из модели при переключении в режим "все LED"
                if (value)
                {
                    SyncFromModel();
                }
            }
        }
    }

    private bool _allLedsMode;

    /// <summary>Флаг анимации — блокирует команды и UI во время выполнения.</summary>
    private bool _isAnimating;

    /// <summary>Флаг анимации — блокирует команды и UI во время выполнения.</summary>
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

    /// <summary>Индекс выполняемой строки в DataGrid (-1 когда не выполняется).</summary>
    private int _executingItemIndex = -1;

    /// <summary>Индекс выполняемой строки в DataGrid (-1 когда не выполняется).</summary>
    public int ExecutingItemIndex
    {
        get => _executingItemIndex;
        private set
        {
            if (_executingItemIndex != value)
            {
                _executingItemIndex = value;
                OnPropertyChanged();
                // Обновляем SelectedSequenceIndex, чтобы DataGrid прокрутил и выделил строку
                if (value >= 0 && value < _sequenceItems.Count)
                {
                    SelectedSequenceIndex = value;
                }
                // Не сбрасываем SelectedSequenceIndex при value == -1 — выделение должно сохраняться
            }
        }
    }

    /// <summary>Кисть предпросмотра цвета, замороженная для потокобезопасности.</summary>
    private SolidColorBrush _colorPreviewBrush = CreateColorBrush();

    // ===== Команды =====
    public ICommand SetRedCommand { get; }
    public ICommand SetGreenCommand { get; }
    public ICommand SetBlueCommand { get; }
    public ICommand SetWhiteCommand { get; }
    public ICommand SetBlackCommand { get; }
    public ICommand SetYellowCommand { get; }
    public ICommand SetCyanCommand { get; }
    public ICommand SetPinkCommand { get; }
    public ICommand OpenFileCommand { get; }
    public ICommand ExecuteCommand { get; }
    public ICommand ExecuteAllCommand { get; }
    public ICommand OptimizeCommand { get; }
    public ICommand ClearCommand { get; }

    /// <summary>Отменяет текущую анимацию "Выполнить всё".</summary>
    public ICommand StopCommand { get; }
    private CancellationTokenSource? _allCts;

    // ===== Модель =====

    /// <summary>Доступ к внутренней модели звезды для рендеринга.</summary>
    internal LedStarModel Star => _star;

    // ===== Данные последовательности =====
    private readonly ObservableCollection<SequenceItem> _sequenceItems = new();
    public ObservableCollection<SequenceItem> SequenceItems => _sequenceItems;
    public string CurrentFileName { get; private set; } = string.Empty;

    /// <summary>Выбранный элемент последовательности в DataGrid.</summary>
    public SequenceItem? SelectedSequenceItem
    {
        get => _selectedSequenceIndex >= 0 && _selectedSequenceIndex < _sequenceItems.Count
            ? _sequenceItems[_selectedSequenceIndex]
            : null;
    }

    /// <summary>Индекс выбранного элемента (для привязки к SelectedIndex DataGrid).</summary>
    private int _selectedSequenceIndex = -1;
    public int SelectedSequenceIndex
    {
        get => _selectedSequenceIndex;
        set
        {
            // Игнорируем -1 от DataGrid при потере фокуса — выделение должно сохраняться
            if (value == -1) return;

            if (_selectedSequenceIndex != value)
            {
                _selectedSequenceIndex = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SelectedSequenceItem));
            }
        }
    }

    // ===== Применение цвета =====

    private void SetColor(int r, int g, int b)
    {
        _red = r;
        _green = g;
        _blue = b;
        _star.Red = r;
        _star.Green = g;
        _star.Blue = b;
        _star.SetAllColors((byte)r, (byte)g, (byte)b);
        UpdateHexFromModel();
        OnPropertyChanged(nameof(Red));
        OnPropertyChanged(nameof(Green));
        OnPropertyChanged(nameof(Blue));
        InvalidateColorBrush();
        OnPropertyChanged(nameof(ColorPreviewBrush));

        if (!_allLedsMode)
        {
            UpdateSelectedLedColor();
        }
    }

    private void SyncFromModel()
    {
        Red = _star.Red;
        Green = _star.Green;
        Blue = _star.Blue;
    }

    private void UpdateSelectedLedColor()
    {
        var color = _star.GetLedColor(_selectedLedIndex);
        Red = color.R;
        Green = color.G;
        Blue = color.B;
    }

    // ===== Парсинг HEX =====

    private void ParseHexValue(string text)
    {
        var hex = HexValidator.ExtractHex(text);
        if (hex.Length == 6 && int.TryParse(hex, NumberStyles.HexNumber, null, out int color))
        {
            _star.Red = (color >> 16) & 0xFF;
            _star.Green = (color >> 8) & 0xFF;
            _star.Blue = color & 0xFF;
            _star.SetAllColors((byte)((color >> 16) & 0xFF), (byte)((color >> 8) & 0xFF), (byte)(color & 0xFF));
            SyncFromModel();
        }
        else if (hex.Length == 6)
        {
            // Неверный HEX — сбросить к текущему значению
            UpdateHexFromModel();
        }
    }

    private void UpdateHexFromModel()
    {
        HexValue = HexValidator.FormatHex((byte)_star.Red, (byte)_star.Green, (byte)_star.Blue);
    }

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
            _selectedSequenceIndex = -1;

            var parsedItems = FileParser.Parse(fileName);
            foreach (var item in parsedItems)
            {
                _sequenceItems.Add(item);
            }
            CurrentFileName = Path.GetFileName(fileName);
            
            // Выделяем первый элемент после загрузки
            if (_sequenceItems.Count > 0)
            {
                SelectedSequenceIndex = 0;
                // Программно устанавливаем SelectedIndex в DataGrid
                System.Windows.Application.Current.Dispatcher.BeginInvoke(
                    new System.Action(() =>
                    {
                        var mainWindow = System.Windows.Application.Current.MainWindow as MainWindow;
                        if (mainWindow != null && _sequenceItems.Count > 0)
                        {
                            mainWindow.SequenceDataGrid.SelectedIndex = 0;
                        }
                    }),
                    System.Windows.Threading.DispatcherPriority.ContextIdle);
            }
        }
        catch (Exception ex)
        {
            _sequenceItems.Clear();
            _selectedSequenceIndex = -1;
            CurrentFileName = string.Empty;
            System.Windows.MessageBox.Show(
                string.Format(ErrorMessages.FileLoadError, ex.Message),
                ErrorMessages.FileLoadErrorTitle,
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
        }
    }

    // ===== Очистка =====

    /// <summary>Очищает загруженную последовательность.</summary>
    private void ClearSequence()
    {
        _sequenceItems.Clear();
        _selectedSequenceIndex = -1;
        OnPropertyChanged(nameof(SelectedSequenceItem));
        OnPropertyChanged(nameof(SelectedSequenceIndex));
        CurrentFileName = string.Empty;
    }

    // ===== Анимация =====

    /// <summary>Выполнить анимацию выбранного элемента.</summary>
    private async Task ExecuteSelectedAsync()
    {
        if (_selectedSequenceIndex < 0 || _selectedSequenceIndex >= _sequenceItems.Count)
            return;

        IsAnimationRunning = true;
        ExecutingItemIndex = _selectedSequenceIndex;
        try
        {
            await ExecuteItemAsync(_sequenceItems[_selectedSequenceIndex]);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"Ошибка анимации:\n{ex.Message}",
                "Ошибка",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
        }
        finally
        {
            IsAnimationRunning = false;
            ExecutingItemIndex = -1;
        }
    }

    /// <summary>Выполнить анимацию всех элементов последовательности.</summary>
    private async Task ExecuteAllAsync()
    {
        if (_sequenceItems.Count == 0)
            return;

        int startIndex = _selectedSequenceIndex >= 0 && _selectedSequenceIndex < _sequenceItems.Count
            ? _selectedSequenceIndex
            : 0;

        _allCts = new CancellationTokenSource();
        var cts = _allCts;
        IsAnimationRunning = true;
        ExecutingItemIndex = startIndex;
        try
        {
            for (int i = startIndex; i < _sequenceItems.Count; i++)
            {
                // Проверяем отмену
                if (cts.Token.IsCancellationRequested)
                    return;

                ExecutingItemIndex = i;
                await ExecuteItemAsync(_sequenceItems[i]);
            }
        }
        catch (OperationCanceledException)
        {
            // Остановка по кнопке — не показываем ошибку
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"Ошибка анимации:\n{ex.Message}",
                "Ошибка",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
        }
        finally
        {
            _allCts?.Dispose();
            _allCts = null;
            IsAnimationRunning = false;
            // SelectedSequenceIndex уже установлен на последний элемент через ExecutingItemIndex
            ExecutingItemIndex = -1;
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
        SyncFromModel();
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

            if (saveDialog.ShowDialog() == true)
            {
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
                    System.Windows.MessageBox.Show(
                        $"Ошибка сохранения:\n{ex.Message}",
                        "Ошибка",
                        System.Windows.MessageBoxButton.OK,
                        System.Windows.MessageBoxImage.Error);
                }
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
