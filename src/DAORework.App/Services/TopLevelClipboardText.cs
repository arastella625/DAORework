using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input.Platform;

namespace DAORework.App.Services;

/// <summary>The <see cref="IClipboardText"/> over the main window's clipboard.</summary>
public sealed class TopLevelClipboardText : IClipboardText
{
    public async Task SetTextAsync(string text, CancellationToken cancellationToken = default)
    {
        var window = (Avalonia.Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        var clipboard = TopLevel.GetTopLevel(window)?.Clipboard
            ?? throw new InvalidOperationException("The main window is not open, so there is no clipboard to copy to.");
        await clipboard.SetTextAsync(text);
    }
}
