namespace DAORework.Core.Mods.Library;

/// <summary>
/// A game texture that a texture tool saved as a picture (#356). The tool names it with the texture's hash, as
/// <c>##0x5f4d60ae!0x1814cd01_txtr_1024x1024.png</c>, or with <c>_txtr</c> in it. It is a texture sheet for the game,
/// not a preview, so it is never one of a mod's pictures (ADR-0049 §1). Pure.
/// </summary>
public static class TextureDumps
{
    /// <summary>Whether <paramref name="relativePath"/> is named as a texture tool names what it saves.</summary>
    public static bool Is(string relativePath)
    {
        ArgumentNullException.ThrowIfNull(relativePath);
        var name = Path.GetFileName(relativePath.Replace('\\', '/'));
        return name.StartsWith("##0x", StringComparison.OrdinalIgnoreCase) || name.Contains("_txtr", StringComparison.OrdinalIgnoreCase);
    }
}
