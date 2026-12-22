using System.Windows.Input;

namespace Folium.ViewModels;

/// <summary>A command that runs a view model action.</summary>
/// <param name="execute">The action.</param>
/// <param name="canExecute">The check that enables the action.</param>
internal sealed class RelayCommand(Action<object?> execute, Func<object?, bool> canExecute) : ICommand
{
    private readonly Action<object?> _execute = execute;
    private readonly Func<object?, bool> _canExecute = canExecute;

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter)
    {
        return _canExecute(parameter);
    }

    public void Execute(object? parameter)
    {
        if (CanExecute(parameter))
        {
            _execute(parameter);
        }
    }

    public void RaiseCanExecuteChanged()
    {
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
