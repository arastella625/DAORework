using DAORework.Core.Mods.Apply;

namespace DAORework.Application.Saves;

/// <param name="ProfileName">The profile whose put-back stopped.</param>
/// <param name="Choice">Finish putting the saves back, or put back the ones there were.</param>
public sealed record RecoverSavesPutBackRequest(string ProfileName, RecoveryChoice Choice);
