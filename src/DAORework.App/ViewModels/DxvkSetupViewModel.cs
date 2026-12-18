using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.App.Services;
using DAORework.Application.Catalog;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// Setting up DXVK, as M4 settled it: its sheet says where to download it, with a button to open that page, and then
/// asks for the file, whose plan it shows. Nothing is downloaded by DAORework (ADR-0013).
/// </summary>
public sealed partial class DxvkSetupViewModel : PageViewModel
{
    /// <summary>The project's releases, where every version of DXVK is.</summary>
    public const string ReleasesPage = "https://github.com/doitsujin/dxvk/releases";

    private static readonly string[] _patterns = ["*.tar.gz", "*.tgz", "*.zip", "*.dll"];

    private readonly IPathPicker _picker;
    private readonly OpenModPage _open;

    public DxvkSetupViewModel(IPathPicker picker, OpenModPage open, ILogger<DxvkSetupViewModel> logger)
        : base(logger)
    {
        _picker = picker;
        _open = open;
    }

    /// <summary>Gets or sets what runs once a file is chosen: its plan is shown on the same sheet.</summary>
    public Func<string, CancellationToken, Task>? ChosenAsync { get; set; }

    [ObservableProperty]
    public partial bool IsShown { get; set; }

    /// <summary>Gets the file chosen, by its name alone, or null until one is.</summary>
    [ObservableProperty]
    public partial string? Chosen { get; set; }

    public void Close()
    {
        IsShown = false;
        Chosen = null;
        ReportSuccess(string.Empty);
    }

    /// <summary>Says on the sheet why the file chosen can't be set up, such as one with no DXVK in it.</summary>
    public void CouldNotPlan(string message) => ReportFailure(message);

    [RelayCommand]
    private void OpenPage()
    {
        if (_open.Execute(ReleasesPage).Error is { } error)
        {
            ReportError(error);
        }
    }

    [RelayCommand]
    private Task ChooseAsync(CancellationToken cancellationToken) =>
        GuardAsync(
            async token =>
            {
                if (await _picker.PickFileAsync("Choose the DXVK file you downloaded", "DXVK", _patterns, token) is not { } file)
                {
                    return;
                }

                ReportSuccess(string.Empty);
                Chosen = null;
                if (ChosenAsync is not null)
                {
                    await ChosenAsync(file, token);
                }

                // Only once its plan is shown, as a file refused isn't ready; and not if the sheet was cancelled meanwhile.
                if (!IsError && IsShown)
                {
                    Chosen = Path.GetFileName(file);
                }
            },
            cancellationToken);
}
