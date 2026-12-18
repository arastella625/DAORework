using DAORework.Core.Mods.Conflicts;
using DAORework.Core.Mods.Planning;

namespace DAORework.App.ViewModels;

/// <summary>
/// One override file that more than one active mod ships (P2.5-05, the P2-02 scanner): which mods ship it and whose copy
/// the game gets. The mod later in the load order wins.
/// </summary>
public sealed record FileConflictRow(string FileName, string Winner, string Detail)
{
    private const int FilesNamed = 3;

    /// <summary>Gets a value indicating whether every copy is the same, so the order changes nothing for this file.</summary>
    public bool SameContent { get; init; }

    /// <summary>Gets a value indicating whether the mods' copies are merged into one, so every mod's part works (ADR-0025).</summary>
    public bool IsCombined { get; init; }

    /// <summary>Gets a value indicating whether one mod's copy is used and the others' aren't, which the crossed banners show.</summary>
    public bool OneModWins { get; init; }

    /// <summary>Gets how many files the row stands for.</summary>
    public int FileCount { get; init; } = 1;

    /// <summary>Gets what can go wrong here, which orders the rows (P2.6-54).</summary>
    public SharedFileImpact Impact { get; init; } = SharedFileImpact.Other;

    /// <summary>Gets the file as a player would say it, such as <i>Alistair's conversation</i>, when its name makes that plain.</summary>
    public string? PlainName { get; init; }

    /// <summary>Gets a value indicating whether this is worth a player's attention, so it shows in amber.</summary>
    public bool IsRisky => Impact == SharedFileImpact.CouldBreakQuests && !SameContent;

    /// <summary>Gets a value indicating whether the overlap makes no difference to play: only looks, or the same in each mod.</summary>
    public bool IsHarmless => !IsCombined && (SameContent || Impact == SharedFileImpact.Looks);

    /// <summary>Gets the tag of one that is harmless; the others are under a heading that says it.</summary>
    public string Badge => SameContent ? "Same in each" : "Only looks";

    /// <summary>Many files the same mods share, as one row (P2.6-16).</summary>
    public static FileConflictRow From(SharedFileGroup group)
    {
        ArgumentNullException.ThrowIfNull(group);
        var more = group.FileNames.Count - FilesNamed;
        var names = string.Join(", ", group.FileNames.OrderBy(SharedFileRank.Of).Take(FilesNamed));
        return new FileConflictRow(group.Title, group.Kinds, more > 0 ? $"{names} and {more} more." : $"{names}.")
        {
            SameContent = group.SameContent,
            Impact = group.FileNames.Min(SharedFileRank.Of),
            FileCount = group.FileNames.Count,
        };
    }

    /// <param name="conflict">The conflict the scanner found.</param>
    /// <param name="names">Mod names by id, for the mods in the load order.</param>
    public static FileConflictRow From(OverrideConflict conflict, IReadOnlyDictionary<string, string> names)
    {
        ArgumentNullException.ThrowIfNull(conflict);
        ArgumentNullException.ThrowIfNull(names);
        string Name(string id) => names.TryGetValue(id, out var name) ? name : id;
        var losers = string.Join(", ", conflict.OtherModIds.Select(Name));
        var detail = conflict.SameContent
            ? $"Also in {losers}, with the same content, so the order changes nothing for it."
            : $"Also in {losers}, whose copy is not used.{(SharedFileMeaning.For(conflict.FileName) is { } meaning ? " " + meaning : string.Empty)}";
        return new FileConflictRow(conflict.FileName, $"{Name(conflict.Winner.ModId)} wins", detail)
        {
            SameContent = conflict.SameContent,
            OneModWins = !conflict.SameContent,
            Impact = SharedFileRank.Of(conflict.FileName),
            PlainName = SharedFileNames.For(conflict.FileName),
        };
    }

    /// <summary>A file inside archives, where the game's choice isn't known, with what a player can do about that.</summary>
    /// <param name="conflict">What the mods share.</param>
    /// <param name="mods">The mods, named.</param>
    public static FileConflictRow Packed(PackedConflict conflict, string mods)
    {
        ArgumentNullException.ThrowIfNull(conflict);
        var impact = SharedFileRank.Of(conflict.FileName);
        return new FileConflictRow(conflict.FileName, "Inside an archive", $"In {mods}. The game uses one copy, and DAORework can't tell which. {NextStep(impact)}")
        {
            Impact = impact,
            PlainName = SharedFileNames.For(conflict.FileName),
        };
    }

    /// <summary>Many files the same mods hold inside archives, with the same risk, as one row (P2.6-65).</summary>
    /// <param name="files">What the mods share.</param>
    /// <param name="mods">The mods, named.</param>
    /// <param name="impact">What can go wrong with these files.</param>
    public static FileConflictRow PackedSet(IReadOnlyList<PackedConflict> files, string mods, SharedFileImpact impact)
    {
        ArgumentNullException.ThrowIfNull(files);
        var names = string.Join(", ", files.Take(FilesNamed).Select(f => f.FileName));
        return new FileConflictRow(mods, "Inside an archive", $"{files.Count} files, such as {names}. The game uses one copy of each, and DAORework can't tell which. {NextStepForMany(impact)}")
        {
            Impact = impact,
            FileCount = files.Count,
        };
    }

    private static string NextStepForMany(SharedFileImpact impact) => impact == SharedFileImpact.Looks
        ? "They only change how things look, so you can leave them. If you don't like what you see, turn one of these mods off."
        : NextStep(impact);

    private static string NextStep(SharedFileImpact impact) => impact switch
    {
        SharedFileImpact.Looks => "It only changes how things look, so you can leave it. If you don't like what you see, turn one of these mods off.",
        SharedFileImpact.CouldBreakQuests => "A quest could break. If something goes wrong there, turn one of these mods off to see if it stops, or look for a compatibility patch.",
        _ => "If something seems wrong, turn one of these mods off to see if it stops.",
    };
}
