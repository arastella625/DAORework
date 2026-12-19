using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace DAORework.App.Views;

public sealed partial class OwnLookCard : UserControl
{
    public OwnLookCard()
    {
        InitializeComponent();
        LookName.AddHandler(KeyDownEvent, Keep, RoutingStrategies.Tunnel);
        LookAccent.AddHandler(KeyDownEvent, Keep, RoutingStrategies.Tunnel);
    }

    // The name and colour are kept on leaving the box, so a save doesn't run at every letter; Enter keeps them too.
    private static void Keep(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && sender is TextBox box)
        {
            BindingOperations.GetBindingExpressionBase(box, TextBox.TextProperty)?.UpdateSource();
        }
    }
}
