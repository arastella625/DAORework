using CommunityToolkit.Mvvm.Input;
using DAORework.Application.Abstractions;
using DAORework.Application.Catalog;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// <i>Open the mod's page</i> on the Mods tab (ADR-0034 §7), with a line for when it can't be opened, and the small copies
/// of a mod's pictures that <i>About this mod</i> shows (ADR-0049 §5).
/// </summary>
public sealed partial class ModPageViewModel : PageViewModel
{
    private readonly OpenModPage _open;

    public ModPageViewModel(OpenModPage open, IModThumbnails thumbnails, ILogger<ModPageViewModel> logger)
        : base(logger)
    {
        _open = open;
        Thumbnails = thumbnails;
    }

    public IModThumbnails Thumbnails { get; }

    [RelayCommand]
    private void Open(string? link)
    {
        var result = _open.Execute(link);
        if (result.Error is { } error)
        {
            ReportError(error);
        }
        else
        {
            ReportSuccess(string.Empty);
        }
    }
}
