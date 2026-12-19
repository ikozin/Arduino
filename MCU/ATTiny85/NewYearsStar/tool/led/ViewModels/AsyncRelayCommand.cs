using System.Windows.Input;

namespace LedStarSimulator.ViewModels;

/// <summary>
/// Реализация ICommand для async-методов с поддержкой CanExecute.
/// </summary>
public class AsyncRelayCommand : ICommand
{
    private readonly Func<Task> _execute;
    private readonly Func<bool>? _canExecute;
    private bool _isExecuting;

    public AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    /// <summary>Проверяет, может ли команда быть выполнена.</summary>
    public bool CanExecute(object? parameter)
    {
        if (_isExecuting)
            return false;
        return _canExecute?.Invoke() ?? true;
    }

    /// <summary>Выполняет команду.</summary>
    public void Execute(object? parameter)
    {
        _ = ExecuteCoreAsync();
    }

    private async Task ExecuteCoreAsync()
    {
        _isExecuting = true;
        OnCanExecuteChanged();
        try
        {
            await _execute();
        }
        finally
        {
            _isExecuting = false;
            OnCanExecuteChanged();
        }
    }

    private void OnCanExecuteChanged() => CommandManager.InvalidateRequerySuggested();
}