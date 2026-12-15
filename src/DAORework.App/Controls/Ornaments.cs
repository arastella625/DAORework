using System.Collections.Concurrent;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace DAORework.App.Controls;

/// <summary>
/// The masks in <c>Assets/Ornaments</c>, as <c>art/blender/export_all.py</c> names them (ADR-0052 §2):
/// <c>&lt;mark&gt;@&lt;size&gt;.png</c> and its <c>@2x</c> copy, and <c>&lt;mark&gt;-bare@&lt;size&gt;.png</c> for a plain look.
/// Each is read once. A clip (ADR-0057 §5) is <c>&lt;mark&gt;@&lt;size&gt;-arrive.png</c> or <c>-idle</c>: a strip of frames, read
/// each time it plays and not kept. <c>manifest.txt</c> beside them lists every one, and a test holds the folder to it;
/// <c>lines.txt</c> has the emblems and icons as lines.
/// </summary>
internal static class Ornaments
{
    private const string Folder = "avares://DAORework.App/Assets/Ornaments/";

    private static readonly ConcurrentDictionary<string, Bitmap?> _loaded = new(StringComparer.Ordinal);

    /// <returns>The mask, or null when the App doesn't carry it.</returns>
    public static Bitmap? Load(string mark, int size, bool bare, bool twice) =>
        _loaded.GetOrAdd(FileName(mark, size, bare, twice), Open);

    /// <returns>The strip of the mark's clip <paramref name="clip"/>, such as <c>arrive</c>, or null when the App doesn't carry one.</returns>
    public static Bitmap? LoadClip(string mark, int size, string clip, bool twice) => Open(FileName(mark, size, bare: false, twice, "-" + clip));

    /// <returns>The mask's file, for what works on its pixels, or null when the App doesn't carry it. The caller closes it.</returns>
    public static Stream? OpenFile(string mark, int size, bool twice) => OpenFile(FileName(mark, size, bare: false, twice));

    /// <returns>The emblems and icons as lines, one drawing a line, for a look that draws no masks (ADR-0067 §9).</returns>
    public static IEnumerable<string> ReadLines()
    {
        using var reader = new StreamReader(AssetLoader.Open(new Uri(Folder + "lines.txt")));
        while (reader.ReadLine() is { } line)
        {
            yield return line;
        }
    }

    private static string FileName(string mark, int size, bool bare, bool twice, string clip = "") =>
        $"{mark}{(bare ? "-bare" : string.Empty)}@{size}{(twice ? "@2x" : string.Empty)}{clip}.png";

    private static Bitmap? Open(string name)
    {
        using var stream = OpenFile(name);
        return stream is null ? null : new Bitmap(stream);
    }

    private static Stream? OpenFile(string name)
    {
        var uri = new Uri(Folder + name);
        return AssetLoader.Exists(uri) ? AssetLoader.Open(uri) : null;
    }
}
