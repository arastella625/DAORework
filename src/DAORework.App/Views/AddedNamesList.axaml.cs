using Avalonia;
using Avalonia.Controls;

namespace DAORework.App.Views;

/// <summary>What a mod adds to character creation, by name, on its sheet and in a <i>Turn on</i> preview (ADR-0069).</summary>
public sealed partial class AddedNamesList : UserControl
{
    /// <summary>Defines <see cref="AsWritten"/>.</summary>
    public static readonly StyledProperty<bool> AsWrittenProperty = AvaloniaProperty.Register<AddedNamesList, bool>(nameof(AsWritten));

    public AddedNamesList()
    {
        InitializeComponent();
    }

    /// <summary>Gets or sets a value indicating whether the names show as the mod's files write them rather than tidied.</summary>
    public bool AsWritten
    {
        get => GetValue(AsWrittenProperty);
        set => SetValue(AsWrittenProperty, value);
    }
}
