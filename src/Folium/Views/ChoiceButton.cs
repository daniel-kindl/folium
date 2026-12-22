using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;

namespace Folium.Views;

/// <summary>A tab or a choice. It tells a screen reader whether it is selected. The theme sets the value with the look.</summary>
public sealed class ChoiceButton : Button
{
    /// <summary>Whether the button is the selected one.</summary>
    public static readonly StyledProperty<bool> IsSelectedProperty =
        AvaloniaProperty.Register<ChoiceButton, bool>(nameof(IsSelected));

    /// <summary>Whether the button is the selected one.</summary>
    public bool IsSelected
    {
        get => GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(Button);

    /// <inheritdoc />
    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new Peer(this);
    }

    private sealed class Peer : ButtonAutomationPeer, ISelectionItemProvider
    {
        private readonly ChoiceButton _owner;

        public Peer(ChoiceButton owner) : base(owner)
        {
            _owner = owner;
            owner.PropertyChanged += (_, change) =>
            {
                if (change.Property == IsSelectedProperty)
                {
                    RaisePropertyChangedEvent(SelectionItemPatternIdentifiers.IsSelectedProperty, change.OldValue, change.NewValue);
                }
            };
        }

        public bool IsSelected => _owner.IsSelected;

        public ISelectionProvider? SelectionContainer => null;

        public void AddToSelection()
        {
            Select();
        }

        public void RemoveFromSelection()
        {
            if (IsSelected)
            {
                Invoke();
            }
        }

        public void Select()
        {
            if (!IsSelected)
            {
                Invoke();
            }
        }
    }
}
