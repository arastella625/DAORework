using DAORework.Core.Profiles;
using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>Where a profile's saves are.</summary>
/// <param name="Profile">The profile.</param>
/// <param name="Characters">The full path of its <c>Characters</c> folder, which may not exist yet.</param>
/// <param name="Unfinished">The put-back that didn't finish there, or null.</param>
public sealed record SavesFolder(RuntimeProfile Profile, string Characters, SavesPutBackJournal? Unfinished);
