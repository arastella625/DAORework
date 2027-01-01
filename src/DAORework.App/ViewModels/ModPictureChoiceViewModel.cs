using CommunityToolkit.Mvvm.Input;
using DAORework.App.Services;
using DAORework.Application.Mods.Library;
using DAORework.Core.Common;
using DAORework.Core.Mods.Library;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// <i>Add a picture</i> and picking which picture leads, on <i>About this mod</i> (ADR-0049 §4, P2.10-04). Both work off
/// the window's thread (ADR-0061), then the Library reads again so the row, its card and the page show the new lead.
/// </summary>
public sealed partial class ModPictureChoiceViewModel : PageViewModel
{
    private static readonly string[] _patterns = [.. ModWords.PictureExtensions.Select(e => "*" + e)];

    private readonly AddModPicture _add;
    private readonly ChooseLeadPicture _choose;
    private readonly IPathPicker _picker;

    public ModPictureChoiceViewModel(AddModPicture add, ChooseLeadPicture choose, IPathPicker picker, ILogger<ModPictureChoiceViewModel> logger)
        : base(logger)
    {
        _add = add;
        _choose = choose;
        _picker = picker;
    }

    /// <summary>Gets or sets what runs once a mod's pictures changed: the Library reading again, set by the Mods tab.</summary>
    public Func<CancellationToken, Task>? AfterChangeAsync { get; set; }

    /// <summary>Clears what the last change said, as another mod's page opens or the list comes back.</summary>
    public void Forget() => ReportSuccess(string.Empty);

    [RelayCommand]
    private Task AddAsync(LibraryModRow? mod, CancellationToken cancellationToken) =>
        GuardAsync(
            async token =>
            {
                if (mod is null || await _picker.PickFileAsync($"Choose a picture for {mod.Title}", "Pictures", _patterns, token) is not { } path)
                {
                    return;
                }

                if (await ChangedAsync(() => _add.ExecuteAsync(mod.Id, path, token), token))
                {
                    ReportSuccess("Added. Your picture shows first now, and your file is not changed.");
                }
            },
            cancellationToken);

    [RelayCommand]
    private Task ShowFirstAsync(ModPictureThumb? picture, CancellationToken cancellationToken) =>
        GuardAsync(
            async token =>
            {
                if (picture is null || picture.IsLead)
                {
                    return;
                }

                if (await ChangedAsync(() => _choose.ExecuteAsync(picture.ModId, picture.Path, token), token))
                {
                    ReportSuccess(string.Empty);
                }
            },
            cancellationToken);

    private async Task<bool> ChangedAsync(Func<Task<Result<LibraryEntry>>> change, CancellationToken cancellationToken)
    {
        if (!(await Task.Run(change, cancellationToken)).TryGetValue(out _, out var error))
        {
            ReportError(error);
            return false;
        }

        if (AfterChangeAsync is { } after)
        {
            await after(cancellationToken);
        }

        return true;
    }
}
