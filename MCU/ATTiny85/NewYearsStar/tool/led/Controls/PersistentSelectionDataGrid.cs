using System.Windows.Controls;

namespace LedStarSimulator.Controls;

/// <summary>
/// DataGrid с сохранением выделения строки при потере фокуса.
/// Выделение видно всегда — ControlTemplate определяется в XAML (PersistentSelectedRowStyle).
/// Кнопки в левой панели имеют Focusable="False", поэтому фокус не уходит и выделение не сбрасывается.
/// </summary>
public class PersistentSelectionDataGrid : DataGrid
{
}
