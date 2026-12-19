namespace DAORework.App.Services;

/// <summary>Puts text on the clipboard. A port so the view models can be tested without a window.</summary>
public interface IClipboardText
{
    Task SetTextAsync(string text, CancellationToken cancellationToken = default);
}
