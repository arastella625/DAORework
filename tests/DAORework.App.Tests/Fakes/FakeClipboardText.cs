using DAORework.App.Services;

namespace DAORework.App.Tests.Fakes;

/// <summary>Keeps what was copied instead of putting it on the machine's clipboard.</summary>
internal sealed class FakeClipboardText : IClipboardText
{
    public string? Text { get; private set; }

    public Task SetTextAsync(string text, CancellationToken cancellationToken = default)
    {
        Text = text;
        return Task.CompletedTask;
    }
}
