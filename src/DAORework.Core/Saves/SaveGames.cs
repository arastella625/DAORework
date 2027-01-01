namespace DAORework.Core.Saves;

/// <summary>
/// What counts as one save under the <c>Characters</c> folder: its <c>.das</c> file. Each save sits in its own folder
/// with a picture beside it, so a save is counted once, by that file.
/// </summary>
public static class SaveGames
{
    public static bool IsSave(string path) => path.EndsWith(".das", StringComparison.OrdinalIgnoreCase);
}
