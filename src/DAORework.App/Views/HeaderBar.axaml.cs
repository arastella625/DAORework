using Avalonia;
using Avalonia.Controls;

namespace DAORework.App.Views;

public sealed partial class HeaderBar : UserControl
{
    public HeaderBar()
    {
        InitializeComponent();
        LayoutUpdated += (_, _) => OwnHeaderBackdrop.WordsEnd = WordsEnd(); // Before the frame is drawn, as words come and go.
    }

    // The fields and buttons have a background of their own; these are read against what's behind the header.
    private double WordsEnd() =>
        new Control[] { HeaderEmblem, ProfileLabel, ProfilesStatus, LaunchStatus }.Where(words => words.IsEffectivelyVisible)
            .Max(words => (double?)((words.TranslatePoint(default, this)?.X ?? 0) + words.DesiredSize.Width)) ?? 0;
}
