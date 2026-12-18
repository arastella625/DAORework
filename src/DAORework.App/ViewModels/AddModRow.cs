using CommunityToolkit.Mvvm.ComponentModel;
using DAORework.Application.Mods.Library;

namespace DAORework.App.ViewModels;

/// <summary>
/// One new download on the <i>Add mods</i> sheet (ADR-0066 §3, M10): ticked unless it looks like something already
/// held (ADR-0039), with a line saying which it is.
/// </summary>
public sealed partial class AddModRow : ObservableObject
{
    private readonly HeldDownloadRow? _held;

    public AddModRow(NewDownloadRow download, HeldDownload? held)
    {
        ArgumentNullException.ThrowIfNull(download);
        Download = download;
        _held = held is null ? null : new HeldDownloadRow(held);
        IsTicked = held is null;
    }

    public NewDownloadRow Download { get; }

    /// <summary>Gets what it looks like it already is, or null for a mod that's new.</summary>
    public HeldDownload? Held => _held?.Download;

    [ObservableProperty]
    public partial bool IsTicked { get; set; }

    /// <summary>Gets what the sheet says about it: new, or which mod it looks like and where that is.</summary>
    public string Line => _held?.Line ?? "New: not in your Library or your game.";

    /// <summary>Gets a value indicating whether what it looks like is in the game and can be managed instead.</summary>
    public bool CanManage => _held?.CanManage ?? false;

    /// <summary>Gets the name a screen reader hears for its tick.</summary>
    public string TickName => $"Add {Download.Title}";
}
