namespace DAORework.Core.Mods.Library;

/// <summary>
/// The order of a mod's pictures, the lead one first (ADR-0049 §4, §6). The player's own picture leads once added, and
/// the player can pick another to lead. Paths are compared as Windows compares them. Pure.
/// </summary>
public static class PictureOrder
{
    /// <summary>Where the player's own pictures go, inside the mod's Library folder.</summary>
    public const string Folder = "pictures/";

    /// <summary>The pictures with <paramref name="added"/> first; adding one already there only moves it to the front.</summary>
    public static IReadOnlyList<string> WithAdded(IReadOnlyList<string> pictures, string added)
    {
        ArgumentNullException.ThrowIfNull(pictures);
        ArgumentException.ThrowIfNullOrWhiteSpace(added);
        return [added, .. pictures.Where(p => !Same(p, added))];
    }

    /// <summary>The pictures with <paramref name="chosen"/> first, or null when it isn't one of them.</summary>
    public static IReadOnlyList<string>? WithLead(IReadOnlyList<string> pictures, string chosen)
    {
        ArgumentNullException.ThrowIfNull(pictures);
        return pictures.FirstOrDefault(p => Same(p, chosen)) is { } lead ? [lead, .. pictures.Where(p => !Same(p, chosen))] : null;
    }

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
