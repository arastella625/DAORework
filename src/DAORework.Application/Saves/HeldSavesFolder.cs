namespace DAORework.Application.Saves;

/// <summary>A saves folder nothing else in DAORework uses until this is disposed.</summary>
public sealed class HeldSavesFolder(SavesFolder folder, IDisposable hold) : IDisposable
{
    public SavesFolder Folder => folder;

    public void Dispose() => hold.Dispose();
}
