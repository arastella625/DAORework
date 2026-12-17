using Avalonia.Controls;

namespace DAORework.App.Views;

/// <summary>Every preview on the Mods tab, each asked over the whole window (ADR-0066 §4). <see cref="ArrangeBar"/> is the one that isn't.</summary>
public sealed partial class PreviewSheet : UserControl
{
    public PreviewSheet()
    {
        InitializeComponent();
    }
}
