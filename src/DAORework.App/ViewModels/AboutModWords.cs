using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DAORework.App.ViewModels;

/// <summary>
/// What was said since a mod's sheet opened (ADR-0066 §3), such as <i>Done</i> or why its page couldn't be opened. The
/// list says it too, but the sheet is over it, and what it said of another mod before isn't about this one.
/// </summary>
public sealed partial class AboutModWords : ObservableObject
{
    private PageViewModel? _speaker;

    public AboutModWords(AboutModViewModel about, params IReadOnlyList<PageViewModel> speakers)
    {
        ArgumentNullException.ThrowIfNull(about);
        ArgumentNullException.ThrowIfNull(speakers);
        about.Opened += (_, _) => (_speaker, Text, IsError) = (null, string.Empty, false);
        foreach (var speaker in speakers)
        {
            speaker.PropertyChanged += Hear;
        }
    }

    [ObservableProperty]
    public partial string Text { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsError { get; private set; }

    // One that has nothing more to say takes back only its own words: a preview opening clears several.
    private void Hear(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PageViewModel.StatusMessage) && sender is PageViewModel speaker && (speaker.StatusMessage.Length > 0 || speaker == _speaker))
        {
            (_speaker, IsError, Text) = (speaker, speaker.IsError, speaker.StatusMessage);
        }
    }
}
