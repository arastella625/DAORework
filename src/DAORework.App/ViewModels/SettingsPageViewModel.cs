using CommunityToolkit.Mvvm.ComponentModel;

namespace DAORework.App.ViewModels;

/// <summary>
/// Settings (ADR-0066 §6, MOCK-PASSES M7): its parts listed down the side, one shown at a time. <i>Look</i> has the
/// looks as tiles, what is behind the header and, while one of the player's own is on, its editor and its picture (ADR-0017); the other parts
/// show what the window already has, and <i>Troubleshooting</i> adds <see cref="Help"/>.
/// </summary>
public sealed partial class SettingsPageViewModel : ObservableObject
{
    public SettingsPageViewModel(LookListViewModel looks, LookDetailsViewModel details, LookPictureViewModel picture, HelpDetailsViewModel help, OwnHeaderViewModel header)
    {
        Looks = looks;
        Details = details;
        Picture = picture;
        Help = help;
        Header = header;
        looks.WornChanged += (_, look) =>
        {
            details.Edit(look);
            picture.Edit(look);
        };
        details.Saved += (_, look) =>
        {
            looks.Replace(look);
            if (look.Background is not null)
            {
                looks.Repicture(look); // A new colour tints its picture anew; a new name keeps it as it is.
            }

            if (picture.Look?.Id == look.Id)
            {
                picture.Refloor(look); // A new start or colour can move the veil's floor; a slider still settling stays put.
            }
        };
        picture.Changed += (_, look) =>
        {
            looks.Replace(look);
            looks.Repicture(look); // Its tile matches the window as the sliders and Fill the window move it.
        };
        picture.PictureChanged += (_, look) => looks.Repicture(look, newPicture: true); // Same file name, new picture.
    }

    /// <summary>Gets the rail's words, in <see cref="SettingsPart"/>'s order.</summary>
    public static IReadOnlyList<string> PartNames { get; } = ["Look", "This window", "New downloads", "Game folders", "Troubleshooting"];

    public LookListViewModel Looks { get; }

    public LookDetailsViewModel Details { get; }

    public LookPictureViewModel Picture { get; }

    public HelpDetailsViewModel Help { get; }

    /// <summary>Gets what is behind the header (ADR-0065), which the header itself shows too.</summary>
    public OwnHeaderViewModel Header { get; }

    /// <summary>Gets or sets the part shown.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PartIndex))]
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

    public Task LoadAsync(CancellationToken cancellationToken = default) =>
        Task.WhenAll(Looks.LoadAsync(cancellationToken), Header.LoadAsync(cancellationToken));
}
