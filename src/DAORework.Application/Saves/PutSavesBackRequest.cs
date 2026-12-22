using DAORework.Core.Mods.Apply;
using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <param name="ProfileName">The profile whose saves they are.</param>
/// <param name="Agreed">The preview that was agreed to. Nothing is written when it's no longer what would happen.</param>
public sealed record PutSavesBackRequest(string ProfileName, SavesPutBackPlan Agreed)
{
    /// <summary>Gets what hears how many files are in place.</summary>
    public IProgress<ChangeSteps>? Progress { get; init; }
}
