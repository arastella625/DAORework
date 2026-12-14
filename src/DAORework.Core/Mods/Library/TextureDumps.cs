using System.Text.RegularExpressions;

namespace DAORework.Core.Mods.Library;

/// <summary>
/// A texture saved as a picture, which is never one of a mod's pictures (ADR-0049 §1, #356). It is named as the game
/// names a texture, with a type letter after <c>_0</c> (<c>hf_har_ha6_0d.png</c>, <c>robe_0n_l2.png</c>), or as SimPE,
/// The Sims 2's package editor, names one (<c>##0x5f4d60ae!0x1814cd01_txtr_1024x1024.png</c>), as hair converted from
/// The Sims 2 often is. Pure.
/// </summary>
public static partial class TextureDumps
{
    /// <summary>Whether <paramref name="relativePath"/> is named as a texture.</summary>
    public static bool Is(string relativePath)
    {
        ArgumentNullException.ThrowIfNull(relativePath);
        var stem = Path.GetFileNameWithoutExtension(relativePath.Replace('\\', '/'));
        return stem.StartsWith("##0x", StringComparison.OrdinalIgnoreCase) || TextureName().IsMatch(stem);
    }

    // SimPE's suffix, with its alpha and size parts, or the game's type letter with an optional level of detail.
    [GeneratedRegex(@"(_txtr(_alpha)?(_\d+x\d+)?|_0[a-z](_?l[23])?)$", RegexOptions.IgnoreCase)]
    private static partial Regex TextureName();
}
