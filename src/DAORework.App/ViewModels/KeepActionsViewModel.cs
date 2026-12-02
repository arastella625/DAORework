namespace DAORework.App.ViewModels;

/// <summary><i>Keep this one</i>, <i>Keep one of each</i> and <i>Remove from Library</i> (ADR-0039), grouped so the Library's actions stay within five dependencies.</summary>
public sealed class KeepActionsViewModel(KeepCopyViewModel keepCopy, KeepEachViewModel keepEach, RemoveModViewModel removeMod)
{
    public KeepCopyViewModel KeepCopy { get; } = keepCopy;

    public KeepEachViewModel KeepEach { get; } = keepEach;

    public RemoveModViewModel RemoveMod { get; } = removeMod;
}
