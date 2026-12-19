using CommunityToolkit.Mvvm.ComponentModel;

namespace DAORework.App.ViewModels;

/// <summary>
/// Settings (ADR-0066 §6, MOCK-PASSES M7): its parts listed down the side, one shown at a time. <i>Look</i> has the
/// looks as tiles and, while one of the player's own is on, its editor and its picture (ADR-0017); the other parts
/// show what the window already has, and <i>Troubleshooting</i> adds <see cref="Help"/>.
/// </summary>
public sealed partial class SettingsPageViewModel : ObservableObject
{
    public SettingsPageViewModel(LookListViewModel looks, LookDetailsViewModel details, LookPictureViewModel picture, HelpDetailsViewModel help)
    {
        Looks = looks;
        Details = details;
        Picture = picture;
        Help = help;
        looks.WornChanged += (_, look) =>
        {
            details.Edit(look);
            picture.Edit(look);
        };
        details.Saved += (_, look) =>
        {
            looks.Replace(look);
            picture.Edit(look); // A new start or colour can move the veil's floor.
        };
        picture.Changed += (_, look) => looks.Replace(look);
    }

    /// <summary>Gets the rail's words, in <see cref="SettingsPart"/>'s order.</summary>
    public static IReadOnlyList<string> PartNames { get; } = ["Look", "This window", "New downloads", "Game folders", "Troubleshooting"];

    public LookListViewModel Looks { get; }

    public LookDetailsViewModel Details { get; }

    public LookPictureViewModel Picture { get; }

    public HelpDetailsViewModel Help { get; }

    /// <summary>Gets or sets the part shown.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PartIndex), nameof(ShowsLook), nameof(ShowsThisWindow), nameof(ShowsNewDownloads))]
    [NotifyPropertyChangedFor(nameof(ShowsGameFolders), nameof(ShowsTroubleshooting))]
    public partial SettingsPart Part { get; set; }

    /// <summary>Gets or sets the part shown as the rail's index; the rail never leaves none picked.</summary>
    public int PartIndex
    {
        get
        {
            return (int)Part;
        }

        set
        {
            if (Enum.IsDefined((SettingsPart)value))
            {
                Part = (SettingsPart)value;
            }
            else
            {
                OnPropertyChanged(); // Pressing the picked part again would unpick it; it stays picked.
            }
        }
    }

    public bool ShowsLook => Part == SettingsPart.Look;

    public bool ShowsThisWindow => Part == SettingsPart.ThisWindow;

    public bool ShowsNewDownloads => Part == SettingsPart.NewDownloads;

    public bool ShowsGameFolders => Part == SettingsPart.GameFolders;

    public bool ShowsTroubleshooting => Part == SettingsPart.Troubleshooting;

    public Task LoadAsync(CancellationToken cancellationToken = default) => Looks.LoadAsync(cancellationToken);
}
