namespace DAORework.Core.Saves;

/// <summary>Why a backup was made (ADR-0068 §4), which its file name says.</summary>
public enum SaveBackupKind
{
    /// <summary>The player asked for it, with <i>Back up now</i>.</summary>
    Ordinary,

    /// <summary>Taken of the saves there were just before others were put back: what <i>Undo</i> goes back to.</summary>
    BeforePutBack,
}
