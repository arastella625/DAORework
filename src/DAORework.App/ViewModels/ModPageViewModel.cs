using CommunityToolkit.Mvvm.Input;
using DAORework.Application.Abstractions;
using DAORework.Application.Catalog;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// <i>Open the mod's page</i> on the Mods tab (ADR-0034 §7), with a line for when it can't be opened, and the small copies
/// of a mod's pictures that <i>About this mod</i> shows (ADR-0049 §5), with adding one and picking the lead (§4).
/// </summary>
public sealed partial class ModPageViewModel : PageViewModel
{
    private readonly OpenModPage _open;

    public ModPageViewModel(OpenModPage open, IModThumbnails thumbnails, ModPictureChoiceViewModel pictures, ILogger<ModPageViewModel> logger, NexusCheckViewModel? nexus = null)
        : base(logger)
    {
        _open = open;
        Thumbnails = thumbnails;
        Pictures = pictures;
        Nexus = nexus;
    }

    public IModThumbnails Thumbnails { get; }

    /// <summary>Gets <i>Add a picture</i> and picking the lead one.</summary>
    public ModPictureChoiceViewModel Pictures { get; }

    /// <summary>Gets <i>Check with Nexus</i>, or null in every build but the test build for Nexus (ADR-0074 §7).</summary>
    public NexusCheckViewModel? Nexus { get; }

    /// <summary>Follows the mod whose sheet is open, so nothing said of the one before is left on it.</summary>
    public void Follow(AboutModViewModel about)
    {
        ArgumentNullException.ThrowIfNull(about);
        about.Opened += (_, _) => Pictures.Forget();
        Nexus?.Follow(about);
    }

    [RelayCommand]
    private void Open(string? link)
    {
        ReportSuccess(string.Empty); // The same words again would be no news to the next mod's sheet.
        if (_open.Execute(link).Error is { } error)
        {
            ReportError(error);
        }
    }
}
