using Avalonia.Controls;

namespace DAORework.App.Views;

/// <summary><i>Arrange</i>'s own preview, docked below the list so that more mods can be moved before <i>Apply</i> (ADR-0066 §4).</summary>
public sealed partial class ArrangeBar : UserControl
{
    public ArrangeBar()
    {
        InitializeComponent();
    }
}
