using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.Application.Abstractions;
using DAORework.Application.Mods.Nexus;
using DAORework.Core.Mods.Library;
using DAORework.Core.Mods.Nexus;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// <i>Check with Nexus</i> on <i>About this mod</i> (ADR-0074), its switch in Settings, and the box for the tester's key.
/// Only the test build for Nexus has one. The first press says what is sent; after a yes, one press is one request.
/// </summary>
public sealed partial class NexusCheckViewModel : PageViewModel
{
    private readonly GetNexusChecks _get;
    private readonly SetNexusAllowed _allow;
    private readonly CheckDownloadWithNexus _check;
    private readonly NexusPersonalKey _key;
    private LibraryModRow? _mod;

    public NexusCheckViewModel(GetNexusChecks get, SetNexusAllowed allow, CheckDownloadWithNexus check, NexusPersonalKey key, ILogger<NexusCheckViewModel> logger)
        : base(logger)
    {
        _get = get;
        _allow = allow;
        _check = check;
        _key = key;
    }

    /// <summary>Gets or sets the tester's personal API key: in memory until the window closes, and never saved.</summary>
    public string Key
    {
        get
        {
            return _key.Value;
        }

        set
        {
            _key.Value = (value ?? string.Empty).Trim();
            OnPropertyChanged();
        }
    }

    /// <summary>Gets a value indicating whether the player said yes to asking Nexus.</summary>
    [ObservableProperty]
    public partial bool IsAllowed { get; private set; }

    /// <summary>Gets a value indicating whether the first question is up: what is sent, and where.</summary>
    [ObservableProperty]
    public partial bool IsAsking { get; private set; }

    /// <summary>Gets a value indicating whether the mod shown has a download to ask about.</summary>
    [ObservableProperty]
    public partial bool HasDownload { get; private set; }

    /// <summary>Gets what Nexus said about the mod shown, or null when it wasn't asked.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Words), nameof(IsQuarantined), nameof(PageLink))]
    public partial NexusAnswer? Answer { get; private set; }

    public string? Words => Answer is { } answer ? NexusWords.Of(answer) : null;

    public bool IsQuarantined => Answer?.Kind == NexusAnswerKind.Quarantined;

    public string? PageLink => Answer?.ModId is { } id ? NexusMatch.PageLink(id) : null;

    /// <summary>Follows the mod whose sheet is open.</summary>
    public void Follow(AboutModViewModel about)
    {
        ArgumentNullException.ThrowIfNull(about);
        about.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(AboutModViewModel.Mod))
            {
                _ = ShowAsync(about.Mod);
            }
        };
    }

    /// <summary>Reads whether asking is on, for Settings.</summary>
    public Task LoadAsync(CancellationToken cancellationToken = default) => ReadAsync(null, cancellationToken);

    private async Task ShowAsync(LibraryModRow? mod)
    {
        var isSameMod = mod is not null && mod.Id == _mod?.Id && mod.Download == _mod.Download;
        _mod = mod;
        if (isSameMod)
        {
            return; // The Library read again; what was said still stands.
        }

        (HasDownload, Answer, IsAsking) = (mod?.Download is not null, null, false);
        ReportStatus(string.Empty);
        if (mod?.Download is { } download)
        {
            await ReadAsync(download, CancellationToken.None);
        }
    }

    // Not guarded by IsBusy: reading what was kept isn't asking Nexus.
    private async Task ReadAsync(DownloadedFile? download, CancellationToken cancellationToken)
    {
        try
        {
            if (!(await Task.Run(() => _get.ExecuteAsync(cancellationToken), cancellationToken)).TryGetValue(out var checks, out var error))
            {
                ReportFailure(error.Message);
                return;
            }

            IsAllowed = checks.Allowed;
            if (download is not null && _mod?.Download == download)
            {
                Answer = checks.Answers.GetValueOrDefault(download.Md5);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogUnexpected(exception);
            ReportFailure("Couldn't read what Nexus said before.");
        }
    }

    [RelayCommand]
    private Task CheckAsync(CancellationToken cancellationToken)
    {
        if (IsAllowed)
        {
            return AskNexusAsync(cancellationToken);
        }

        IsAsking = true;
        return Task.CompletedTask;
    }

    [RelayCommand]
    private void NotNow() => IsAsking = false;

    /// <summary>The first question's <i>Check</i>: remembers the yes, then asks.</summary>
    [RelayCommand]
    private async Task AgreeAsync(CancellationToken cancellationToken)
    {
        IsAsking = false;
        await SetAllowedAsync(allowed: true, cancellationToken);
        if (IsAllowed)
        {
            await CheckCommand.ExecuteAsync(null); // Through the button's own command, so it can't be pressed again meanwhile.
        }
    }

    [RelayCommand]
    private Task TurnOnAsync(CancellationToken cancellationToken) => SetAllowedAsync(allowed: true, cancellationToken);

    [RelayCommand]
    private Task TurnOffAsync(CancellationToken cancellationToken) => SetAllowedAsync(allowed: false, cancellationToken);

    private Task SetAllowedAsync(bool allowed, CancellationToken cancellationToken) => GuardAsync(
        async token =>
        {
            if ((await Task.Run(() => _allow.ExecuteAsync(allowed, token), token)).TryGetValue(out var checks, out var error))
            {
                IsAllowed = checks.Allowed;
            }
            else
            {
                ReportFailure(error.Message);
            }
        },
        cancellationToken);

    private Task AskNexusAsync(CancellationToken cancellationToken) => GuardAsync(
        async token =>
        {
            if (_mod?.Download is not { } download)
            {
                return;
            }

            ReportStatus(string.Empty);
            var asked = await Task.Run(() => _check.ExecuteAsync(download, token), token);
            if (_mod?.Download != download)
            {
                return; // Another mod is shown by now; the answer is kept for this one.
            }

            if (asked.TryGetValue(out var answer, out var error))
            {
                Answer = answer;
            }
            else
            {
                ReportFailure(error.Message);
            }
        },
        cancellationToken);
}
