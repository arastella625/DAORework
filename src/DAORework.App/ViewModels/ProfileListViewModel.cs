using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DAORework.Application.Profiles;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>The profile menu in the header, and the sheet it makes a new one in: tells the pages which one is selected.</summary>
public sealed partial class ProfileListViewModel : PageViewModel
{
    private readonly ListProfiles _listProfiles;
    private readonly CreateProfile _createProfile;
    private bool _isOnNew;
    private bool _asksForNew;

    public ProfileListViewModel(ListProfiles listProfiles, CreateProfile createProfile, ILogger<ProfileListViewModel> logger)
        : base(logger)
    {
        _listProfiles = listProfiles;
        _createProfile = createProfile;
        NewProfileName = string.Empty;
    }

    public event EventHandler<string?>? SelectionChanged;

    /// <summary>Gets or sets what runs once the first profile has been created and selected: the first-run flow (P2.5-07).</summary>
    public Func<CancellationToken, Task>? AfterFirstProfileAsync { get; set; }

    public ObservableCollection<string> Profiles { get; } = [];

    /// <summary>Gets the header's menu: each profile, then <i>New profile…</i>.</summary>
    public IReadOnlyList<ProfileEntry> Menu => [.. Profiles.Select(name => new ProfileEntry(name)), ProfileEntry.New];

    /// <summary>
    /// Gets or sets the menu's line for the selected profile. <i>New profile…</i> never stays chosen: picked from the open menu
    /// it brings up its sheet, and reached with the menu closed, by an arrow key or the wheel, it does nothing.
    /// </summary>
    public ProfileEntry? SelectedEntry
    {
        get
        {
            return _isOnNew ? ProfileEntry.New : Menu.FirstOrDefault(entry => !entry.IsNew && entry.Name == SelectedProfile);
        }

        set
        {
            if (value is { IsNew: true })
            {
                (_isOnNew, _asksForNew) = (true, IsMenuOpen);
                _ = ChooseAgainAsync();
            }
            else if (value is not null)
            {
                SelectedProfile = value.Name;
            }
        }
    }

    [ObservableProperty]
    public partial bool IsMenuOpen { get; set; }

    /// <summary>Gets a value indicating whether the player has no profile yet, once the list has been read.</summary>
    [ObservableProperty]
    public partial bool HasNone { get; private set; }

    /// <summary>Gets a value indicating whether the sheet that names a new profile is up. It shows the status line meanwhile.</summary>
    [ObservableProperty]
    public partial bool IsNaming { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedEntry))]
    public partial string? SelectedProfile { get; set; }

    [ObservableProperty]
    public partial string NewProfileName { get; set; }

    public Task LoadAsync(CancellationToken cancellationToken = default) =>
        GuardAsync(
            async token =>
            {
                await RefreshAsync(token);
                SelectedProfile ??= Profiles.FirstOrDefault();
            },
            cancellationToken);

    [RelayCommand]
    private void NewProfile()
    {
        NewProfileName = string.Empty;
        ReportStatus(string.Empty);
        IsNaming = true;
    }

    [RelayCommand]
    private void CancelNewProfile()
    {
        // While it's being made it's too late to change your mind: it would turn up anyway.
        if (!CreateProfileCommand.IsRunning)
        {
            ReportStatus(string.Empty);
            IsNaming = false;
        }
    }

    [RelayCommand]
    private Task CreateProfileAsync(CancellationToken cancellationToken) =>
        GuardAsync(
            async token =>
            {
                // Creating it again would start that one over, and lose the folders chosen for it.
                if (Profiles.FirstOrDefault(name => string.Equals(name, NewProfileName.Trim(), StringComparison.OrdinalIgnoreCase)) is { } taken)
                {
                    ReportFailure($"You already have a profile called {taken}. Give this one another name.");
                    return;
                }

                var first = Profiles.Count == 0;
                var request = new CreateProfileRequest(NewProfileName); // Read here, on the window's thread.
                var result = await Task.Run(() => _createProfile.ExecuteAsync(request, token), token);
                if (!result.TryGetValue(out var profile, out var error))
                {
                    ReportError(error);
                    return;
                }

                NewProfileName = string.Empty;
                await RefreshAsync(token);
                SelectedProfile = profile.Name;
                IsNaming = false;
                ReportSuccess($"Created profile '{profile.Name}'.");
                if (first && AfterFirstProfileAsync is not null)
                {
                    await AfterFirstProfileAsync(token);
                }
            },
            cancellationToken);

    // The sheet waits for the menu to go, so the focus it gives back is the menu's and not one of its lines'.
    partial void OnIsMenuOpenChanged(bool value)
    {
        if (!value && _asksForNew)
        {
            NewProfile();
        }

        _asksForNew = false;
    }

    // Once the pick is over: put back during it, the menu goes on showing New profile… though the old profile is chosen.
    private async Task ChooseAgainAsync()
    {
        await Task.Yield();
        _isOnNew = false;
        OnPropertyChanged(nameof(SelectedEntry));
    }

    partial void OnSelectedProfileChanged(string? value) => SelectionChanged?.Invoke(this, value);

    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        var names = (await Task.Run(() => _listProfiles.ExecuteAsync(new ListProfilesRequest(), cancellationToken), cancellationToken)).Value;
        var selected = SelectedProfile;
        Profiles.Clear();
        foreach (var name in names.Order(StringComparer.OrdinalIgnoreCase))
        {
            Profiles.Add(name);
        }

        HasNone = Profiles.Count == 0;
        OnPropertyChanged(nameof(Menu));
        SelectedProfile = Profiles.Contains(selected ?? string.Empty) ? selected : null;
        OnPropertyChanged(nameof(SelectedEntry)); // The menu let go of it when it was filled again.
    }
}
