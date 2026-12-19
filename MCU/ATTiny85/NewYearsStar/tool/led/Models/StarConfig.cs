namespace LedStarSimulator.Models;

/// <summary>
/// Константы конфигурации светодиодной звезды.
/// </summary>
public static class StarConfig
{
    /// <summary>Количество LED-элементов.</summary>
    public const int LedCount = 21;

    /// <summary>Внешний радиус звезды (пиксели).</summary>
    public const double OuterRadius = 150.0;

    /// <summary>Коэффициент внутреннего радиуса (отношение к внешнему).</summary>
    public const double InnerRatio = 0.4;

    /// <summary>Радиус одного LED-элемента (пиксели).</summary>
    public const double LedRadius = 14.0;

    /// <summary>Размер Canvas для отрисовки (пиксели).</summary>
    public const double CanvasSize = 500.0;

    /// <summary>Толщина линий связи.</summary>
    public const double LineThickness = 1.5;

    /// <summary>Прозрачность линий связи.</summary>
    public const double LineOpacity = 0.15;

    /// <summary>Прозрачность LED-элемента.</summary>
    public const double LedOpacity = 0.9;

    // ===== Цвета =====

    /// <summary>Цвет начального заполнения LED (жёлтый).</summary>
    public static readonly System.Windows.Media.Color InitialLedColor = System.Windows.Media.Color.FromRgb(255, 200, 50);

    /// <summary>Замороженная кисть выделения выбранного LED (жёлтая).</summary>
    public static readonly System.Windows.Media.SolidColorBrush FrozenSelectedBrush = CreateFrozenBrush(255, 255, 0);

    /// <summary>Замороженная кисть линии связи (потокобезопасная).</summary>
    public static readonly System.Windows.Media.SolidColorBrush FrozenLineBrush = CreateFrozenBrush(255, 255, 255);

    /// <summary>Замороженная кисть текста (потокобезопасная).</summary>
    public static readonly System.Windows.Media.SolidColorBrush FrozenTextBrush = CreateFrozenBrush(255, 255, 255);

    /// <summary>Замороженная кисть обводки LED (потокобезопасная).</summary>
    public static readonly System.Windows.Media.SolidColorBrush FrozenStrokeBrush = CreateFrozenBrush(255, 255, 255);

    private static System.Windows.Media.SolidColorBrush CreateFrozenBrush(byte r, byte g, byte b)
    {
        var brush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}
