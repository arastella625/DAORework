using System.Globalization;

namespace DAORework.Core.Saves;

/// <summary>
/// A backup's file name, <c>{yyyyMMdd-HHmmss-fff}-{4 hex}.zip</c>, with <c>-before</c> after it for one taken before a
/// put-back (ADR-0068 §3). Only a plain file name counts, so a name typed or written down never leads out of its folder.
/// </summary>
public static class SaveBackupNames
{
    private const string TimestampFormat = "yyyyMMdd-HHmmss-fff";
    private const string Extension = ".zip";
    private const string BeforeEnding = "-before" + Extension;

    public static string For(DateTimeOffset madeAt, string unique, SaveBackupKind kind) =>
        $"{madeAt.UtcDateTime.ToString(TimestampFormat, CultureInfo.InvariantCulture)}-{unique}{(kind == SaveBackupKind.BeforePutBack ? BeforeEnding : Extension)}";

    public static SaveBackupKind KindOf(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        return fileName.EndsWith(BeforeEnding, StringComparison.OrdinalIgnoreCase) ? SaveBackupKind.BeforePutBack : SaveBackupKind.Ordinary;
    }

    /// <summary>The file beside a backup that says its put-back was undone, so History no longer shows it (ADR-0068 §4).</summary>
    /// <param name="beforeFile">The backup taken before that put-back.</param>
    public static string UndoneMark(string beforeFile) => beforeFile + ".undone";

    /// <summary>When the backup of this name was made, or null when it isn't a backup's plain file name.</summary>
    public static DateTimeOffset? MadeAt(string? fileName) =>
        fileName?.Length > TimestampFormat.Length
        && fileName.EndsWith(Extension, StringComparison.OrdinalIgnoreCase)
        && fileName.IndexOfAny(['/', '\\', ':']) < 0
        && !fileName.Contains("..", StringComparison.Ordinal)
        && DateTimeOffset.TryParseExact(fileName[..TimestampFormat.Length], TimestampFormat, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var made)
            ? made
            : null;
}
