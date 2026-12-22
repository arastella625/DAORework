using DAORework.Core.Profiles;

namespace DAORework.Application.Saves;

/// <summary>Where a profile's saves are.</summary>
/// <param name="Profile">The profile.</param>
/// <param name="Characters">The full path of its <c>Characters</c> folder, which may not exist yet.</param>
/// <param name="RealPath">The same folder with every link followed: what is locked, and what an unfinished put-back is told apart by.</param>
/// <param name="Unfinished">The put-back that didn't finish there, or null.</param>
public sealed record SavesFolder(RuntimeProfile Profile, string Characters, string RealPath, UnfinishedPutBack? Unfinished)
{
    /// <summary>Gets the profile whose backups are read: the one that started the unfinished put-back, or this one.</summary>
    public string BackupsProfile => Unfinished?.ProfileName ?? Profile.Name;
}
