using System.ComponentModel;

namespace Folium.ViewModels;

/// <summary>Tells the view when a property of the model changes.</summary>
public abstract class ObservableModel : INotifyPropertyChanged
{
    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    private protected void Raise(params ReadOnlySpan<string> propertyNames)
    {
        foreach (string name in propertyNames)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
