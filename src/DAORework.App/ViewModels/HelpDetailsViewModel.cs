using CommunityToolkit.Mvvm.Input;
using DAORework.App.Services;
using DAORework.Application.Support;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// <i>Ask for help</i> under Settings › <i>Troubleshooting</i> (MOCK-PASSES M7): copies the profile's folders, its mods
/// and the last check as text to paste where the player asks. Nothing is sent.
/// </summary>
public sealed partial class HelpDetailsViewModel : PageViewModel
{
    private readonly DescribeForHelp _describe;
    private readonly IClipboardText _clipboard;

    public HelpDetailsViewModel(DescribeForHelp describe, IClipboardText clipboard, ILogger<HelpDetailsViewModel> logger)
        : base(logger)
    {
        _describe = describe;
        _clipboard = clipboard;
    }

    [RelayCommand]
    private Task CopyAsync(DiagnosticsPageViewModel check, CancellationToken cancellationToken) =>
        GuardAsync(
            async token =>
            {
                if (check.ProfileName is not { } profileName)
                {
                    ReportFailure("Choose a profile first, so there's a game to describe.");
                    return;
                }

                var request = new DescribeForHelpRequest(profileName, check.Outcome is null ? null : [.. check.Issues]); // Read here, on the window's thread.
                if (!(await Task.Run(() => _describe.ExecuteAsync(request, token), token)).TryGetValue(out var text, out var error))
                {
                    ReportError(error);
                    return;
                }

                await _clipboard.SetTextAsync(text, token);
                ReportSuccess("Copied. Paste it wherever you're asking for help.");
            },
            cancellationToken);
}
