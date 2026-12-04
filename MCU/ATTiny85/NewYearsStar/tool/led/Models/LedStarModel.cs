using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace LedStarSimulator.Models;

/// <summary>
/// Модель управления цветом светодиодной звезды.
/// </summary>
public class LedStarModel
{
    public int Count => StarConfig.LedCount;

    public int SelectedLedIndex
    {
        get => _selectedLedIndex;
        set
        {
            if (_selectedLedIndex != value)
            {
                _selectedLedIndex = ClampIndex(value);
                SelectedLedIndexChanged?.Invoke(this, _selectedLedIndex);
            }
        }
    }

    public bool AllLedsMode
    {
        get => _allLedsMode;
        set
        {
            if (_allLedsMode != value)
            {
                _allLedsMode = value;
                OnPropertyChanged(nameof(AllLedsMode));
            }
        }
    }

    private bool _allLedsMode = true;

    public int Red
    {
        get => _red;
        set
        {
            if (_red != value)
            {
                _red = Clamp(value);
                OnPropertyChanged(nameof(Red));
            }
        }
    }

    public int Green
    {
        get => _green;
        set
        {
            if (_green != value)
            {
                _green = Clamp(value);
                OnPropertyChanged(nameof(Green));
            }
        }
    }

    public int Blue
    {
        get => _blue;
        set
        {
            if (_blue != value)
            {
                _blue = Clamp(value);
                OnPropertyChanged(nameof(Blue));
            }
        }
    }

    public event EventHandler? Changed;

    public event EventHandler<int>? SelectedLedIndexChanged;
    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public Color Color => Color.FromRgb((byte)Red, (byte)Green, (byte)Blue);
    public Color[] LedColors => _ledColors;

    private int _selectedLedIndex = 0;
    private int _red = 255;
    private int _green = 200;
    private int _blue = 50;

    private readonly Color[] _ledColors;

    public LedStarModel()
    {
        _ledColors = new Color[StarConfig.LedCount];
        var defaultColor = Color.FromRgb((byte)_red, (byte)_green, (byte)_blue);
        for (int i = 0; i < _ledColors.Length; i++)
            _ledColors[i] = defaultColor;
    }

    /// <summary>
    /// Устанавливает цвет для конкретного LED.
    /// </summary>
    public void SetLedColor(int index, Color color)
    {
        if (index >= 0 && index < _ledColors.Length)
        {
            _ledColors[index] = color;
        }
    }

    /// <summary>
    /// Устанавливает цвета для всех LED и генерирует Changed.
    /// </summary>
    public void SetAllColors(Color[] colors)
    {
        Array.Copy(colors, _ledColors, _ledColors.Length);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Устанавливает одинаковый цвет для всех LED и генерирует Changed.
    /// </summary>
    public void SetAllColors(Color color)
    {
        for (int i = 0; i < _ledColors.Length; i++)
            _ledColors[i] = color;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Устанавливает одинаковый цвет для всех LED, обновляет Red/Green/Blue.
    /// </summary>
    public void SetAllColors(byte r, byte g, byte b)
    {
        var color = Color.FromRgb(r, g, b);
        for (int i = 0; i < _ledColors.Length; i++)
            _ledColors[i] = color;
        _red = r;
        _green = g;
        _blue = b;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Генерирует событие Changed (вызывается из ViewModel).
    /// </summary>
    public void FireChanged()
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public Color GetLedColor(int index)
    {
        if (index >= 0 && index < _ledColors.Length)
            return _ledColors[index];
        return Color.FromRgb((byte)_red, (byte)_green, (byte)_blue);
    }

    private static int Clamp(int v) => v < 0 ? 0 : v > 255 ? 255 : v;
    private static int ClampIndex(int index) => index < 0 ? 0 : index >= StarConfig.LedCount ? StarConfig.LedCount - 1 : index;
}
