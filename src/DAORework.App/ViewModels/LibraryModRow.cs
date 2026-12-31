using System.Globalization;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using DAORework.Core.Common;
using DAORework.Core.Mods.AddIns;
using DAORework.Core.Mods.Combining;
using DAORework.Core.Mods.Library;
using DAORework.Core.Mods.Safety;

namespace DAORework.App.ViewModels;

/// <summary>
/// One mod in the Mods tab's <i>Library</i> list (P3-04): its name, a details line, the safety notes worded as the
/// CLI words them (ADR-0018), a warning when its download differs from every known one, and whether it is active in
/// the selected profile's documents folder.
/// </summary>
public sealed partial class LibraryModRow : ObservableObject
{
    private LibraryModRow(string id, string title, string details, IReadOnlyList<string> notes, string? warning)
    {
        Id = id;
        Title = title;
        Details = details;
        Notes = notes;
        Warning = warning;
    }

    public string Id { get; }

    public string Title { get; }

    /// <summary>Gets a value indicating whether the mod is an add-in (a <c>.dazip</c>), rather than an override mod (ADR-0026).</summary>
    public bool IsAddIn { get; private init; }

    /// <summary>Gets its UID in <c>AddIns.xml</c> when it is an add-in, which its Priority is found by (P2.5-23).</summary>
    public string? AddInUid { get; private init; }

    /// <summary>Gets a value indicating whether it comes with options, which can be changed while it is on (ADR-0053 §7).</summary>
    public bool HasOptions { get; private init; }

    /// <summary>Gets a value indicating whether it runs inside the game, so it is turned on by itself (ADR-0033 §3).</summary>
    public bool RunsInGame { get; private init; }

    /// <summary>Gets which of the tiles on Mods counts it.</summary>
    public ModKindFilter Tile => RunsInGame ? ModKindFilter.RunsInGame : IsAddIn ? ModKindFilter.AddIns : ModKindFilter.OverrideMods;

    /// <summary>Gets a value indicating whether its row has a warning or a mark the player should see to.</summary>
    public bool NeedsALook => Warning is not null || HasMark;

    /// <summary>Gets what kind of mod it is, as its <i>Details</i> says it (P2.10-05).</summary>
    public ModKind ModKind { get; private init; }

    public string Details { get; }

    public IReadOnlyList<string> Notes { get; }

    public string? Warning { get; }

    /// <summary>Gets a value indicating whether every game file changes only how things look, so it can't break a quest (ADR-0042).</summary>
    public bool OnlyLooks { get; private init; }

    /// <summary>Gets the bigger mod this one is inside, when it isn't simply a copy of it (ADR-0041).</summary>
    public ModInside? Inside { get; private init; }

    /// <summary>Gets what the button that keeps the bigger mod says.</summary>
    public string? KeepWholeLabel => Inside is { } inside ? $"Keep {ModDisplayName.For(inside.WholeName)}" : null;

    /// <summary>Gets when it was added, for sorting by newest (P2.6-30).</summary>
    public DateTimeOffset AddedAt { get; private init; }

    /// <summary>Gets the page of the known item this mod's download is, or is a copy of (ADR-0034 §7).</summary>
    public string? PageLink { get; private init; }

    /// <summary>Gets the download it was last added from, or null when that wasn't saved (ADR-0074 §5).</summary>
    public DownloadedFile? Download { get; private init; }

    /// <summary>Gets where it stands among the library's copies of this mod, or null when it is the only one (P2.6-18).</summary>
    public ModCopy? Copy { get; private init; }

    /// <summary>Gets what the mod says about itself, from its <c>Manifest.xml</c> or readme, as plain text (ADR-0049 §3).</summary>
    public string? Description { get; private init; }

    /// <summary>Gets who made it, as its <c>Manifest.xml</c> says, or null.</summary>
    public string? Author { get; private init; }

    /// <summary>Gets the pictures it came with, relative to its Library folder, the lead one first (ADR-0049 §1).</summary>
    public IReadOnlyList<string> Pictures { get; private init; } = [];

    [ObservableProperty]
    public partial bool IsActive { get; set; }

    /// <summary>Gets or sets a value indicating whether it is also in the game, so it shows once and turning it on takes that over (ADR-0037).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Glance))]
    public partial bool IsInGame { get; set; }

    /// <summary>Gets or sets what it does to the files it shares with other mods, or null when it shares none that differ (P2.6-33).</summary>
    [ObservableProperty]
    public partial string? ConflictMark { get; set; }

    /// <summary>Gets or sets a value indicating whether a file it shares is of the kind a quest can depend on (P2.6-54), which its row says.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMark), nameof(NeedsALook))]
    public partial bool CouldBreakQuests { get; set; }

    /// <summary>
    /// Gets or sets what a mod that runs in the game says when it is on but a program file it placed is gone or changed
    /// (ADR-0033 §4, P2.8-09), naming the files; null when all are as placed, or it isn't such a mod.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMark), nameof(NeedsALook))]
    public partial string? NotInEffect { get; set; }

    /// <summary>Gets a value indicating whether its row has a line of marks, under the name.</summary>
    public bool HasMark => CouldBreakQuests || NotInEffect is not null;

    /// <summary>Gets or sets its Priority and the files it shares with other add-ins, or null when it isn't an enabled add-in (P2.5-23).</summary>
    [ObservableProperty]
    public partial AddInMark? PriorityMark { get; set; }

    /// <summary>Gets or sets what it adds to character creation, such as <i>Adds 12 hairstyles</i>, or null (P2.10-03).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Glance))]
    public partial string? Adds { get; set; }

    /// <summary>Gets or sets each kind it adds to character creation, by name and who it's for; none when uncounted (P2.11-16, ADR-0069).</summary>
    [ObservableProperty]
    public partial IReadOnlyList<ChargenMorphKindNames> Added { get; set; } = [];

    /// <summary>Gets or sets why nothing it adds is named, when it couldn't be counted; else null (ADR-0069 §1).</summary>
    [ObservableProperty]
    public partial string? CantName { get; set; }

    /// <summary>Gets what its row says under the name: what it adds, and whether it is in the game already (ADR-0050 §2). Its kind and copies are on its page.</summary>
    public string Glance => string.Join(" · ", new[] { Adds, IsInGame ? "Already in your game" : null }.OfType<string>());

    /// <summary>Gets or sets the small copy of its lead picture, or null while it has none to show.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPicture))]
    public partial Bitmap? Picture { get; set; }

    public bool HasPicture => Picture is not null;

    /// <summary>Gets or sets a value indicating whether it is ticked for <i>Activate selected</i> or <i>Deactivate selected</i> (P2.5-14).</summary>
    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <summary>The note for <see cref="NotInEffect"/>: the files by their place in the game folder, and how to put them back.</summary>
    public static string NotInEffectNote(IReadOnlyList<string> files)
    {
        ArgumentNullException.ThrowIfNull(files);
        var them = files.Count == 1 ? "it" : "them";
        return $"Gone or changed since DAORework placed {them}, so the game may not load this mod: {string.Join(", ", files)}. Turn it off and on again to put {them} back.";
    }

    /// <summary>Whether this row says all that <paramref name="other"/> does, so the row on screen can stay (P2.6-49).</summary>
    public bool ShowsTheSameAs(LibraryModRow other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Id == other.Id && Title == other.Title && Details == other.Details && Warning == other.Warning
            && ComesFromTheSame(other) && AddedAt == other.AddedAt && Copy == other.Copy && Inside == other.Inside && Notes.SequenceEqual(other.Notes) && SaysTheSameWordsAs(other);
    }

    /// <param name="entry">The library mod.</param>
    /// <param name="check">How its download compares with the catalog's known downloads, or the error that kept it from being compared.</param>
    /// <param name="copy">Where it stands among its copies, when the library holds it more than once.</param>
    /// <param name="inside">The bigger mod it is inside (ADR-0041), when it is.</param>
    public static LibraryModRow From(LibraryEntry entry, Result<DownloadCheck> check, ModCopy? copy = null, ModInside? inside = null)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(check);
        var imported = entry.ImportedAtUtc.ToLocalTime().ToString("d MMM yyyy", CultureInfo.InvariantCulture);
        var notes = new List<string> { LibraryEntryNotes.Scan(entry) };
        var choices = ModOptions.Find(entry.Mod);
        notes.AddRange(new[] { LibraryEntryNotes.Programs(entry), ModOptions.Note(choices) }.OfType<string>());

        if (entry.Origin.Kind == ModOriginKind.Adopted)
        {
            notes.Add($"Was in {entry.Origin.AdoptedPath} before DAORework managed it.");
        }

        if (RelatedNote(copy, inside) is { } related)
        {
            notes.Add(related);
        }

        var warning = NoteDownload(entry, check, notes);
        return new LibraryModRow(
            entry.Mod.Id,
            ModDisplayName.For(entry.Mod.Name),
            $"{KindOf(entry.Mod)} · {Counted.Of(entry.Mod.Files.Count, "file")} · {new ByteSize(entry.SizeBytes)} · added {imported} from {entry.SourceName}",
            notes,
            warning)
        {
            IsAddIn = entry.Mod.AddInUid is not null,
            AddInUid = entry.Mod.AddInUid,
            HasOptions = choices.Count > 0,
            RunsInGame = entry.Mod.Kind == ModKind.GameProgram,
            ModKind = entry.Mod.Kind,
            AddedAt = entry.ImportedAtUtc,
            PageLink = check.IsSuccess ? check.Value.Item?.Source : null,
            Download = entry.Download,
            Copy = copy,
            Inside = inside,
            OnlyLooks = ChangesOnlyLooks(entry.Mod),
            Description = entry.Description,
            Author = entry.Author,
            Pictures = entry.Pictures ?? [],
        };
    }

    /// <summary>Adds to <paramref name="notes"/> how the download compares with the known ones.</summary>
    /// <returns>What to warn of, or null.</returns>
    private static string? NoteDownload(LibraryEntry entry, Result<DownloadCheck> check, List<string> notes)
    {
        if (!check.TryGetValue(out var download, out var error))
        {
            notes.Add($"It could not be compared with the known downloads: {error.Message}");
            return null;
        }

        string? warning = null;
        if (LibraryEntryNotes.DownloadWarning(entry, download) is { } issue)
        {
            warning = $"{issue.Message} {issue.Recommendation}";
            notes.Add($"Its download differs from the known ones ({issue.Code})."); // A code is for Details only (docs/VOICE.md rule 2).
        }

        if (LibraryEntryNotes.Download(download) is { } note)
        {
            notes.Add(note);
        }

        return warning;
    }

    private bool ComesFromTheSame(LibraryModRow other) => PageLink == other.PageLink && Download == other.Download;

    private bool SaysTheSameWordsAs(LibraryModRow other) =>
        Description == other.Description && Author == other.Author && Pictures.SequenceEqual(other.Pictures);

    private static bool ChangesOnlyLooks(LibraryMod mod) =>
        mod.Files.All(f => NonModFiles.Is(f.RelativePath) || GameDataFiles.Looks.Contains(Path.GetExtension(f.RelativePath)));

    private static string? RelatedNote(ModCopy? copy, ModInside? inside) =>
        copy is not null ? CopyNote(copy) : inside is not null ? InsideNote(inside) : null;

    private static string InsideNote(ModInside inside) =>
        $"Everything in this mod {(inside.ByName ? "looks to be" : "is")} {(inside.ByName ? "in" : "also in")} {ModDisplayName.For(inside.WholeName)}{(inside.ByName ? " too" : string.Empty)}, so you could keep just that one. If this smaller mod is the one you chose, leave it.";

    private static string CopyNote(ModCopy copy)
    {
        var what = (copy.IsPart, copy.AlsoNamed) switch
        {
            (true, { } other) => $"Everything in this mod is also in {ModDisplayName.For(other)}.",
            (true, null) => "Everything in this mod is also in its other copy.",
            (false, { } other) => $"This is the same mod as {ModDisplayName.For(other)}.",
            _ => $"You have {copy.Count} copies of this mod.",
        };
        return $"{what} Select all picks the one that's on, or else the newest.";
    }

    private static string KindOf(LibraryMod mod) => mod.Kind switch
    {
        ModKind.GameProgram => "runs in the game",
        ModKind.AddIn => $"add-in {mod.AddInUid}",
        _ => "override mod",
    };
}
