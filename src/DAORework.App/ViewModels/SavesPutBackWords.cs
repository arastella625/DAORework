using DAORework.Core.Mods.Apply;
using DAORework.Core.Saves;

namespace DAORework.App.ViewModels;

/// <summary>What the sheet asks before saves are put back, undone or settled (ADR-0068 §2, §3), and what is said once done. Pure.</summary>
internal static class SavesPutBackWords
{
    private const string PutThemBack = "Put them back";
    private const string BeforeTitle = "Put back the saves you had before";
    private const string MadeSince = "A save you've made since it stopped stays as it is.";

    public static SavesQuestion Question(SavesPutBackPlan plan) => new(
        plan.IsUndo ? BeforeTitle : "Put these saves back",
        plan.MadeAtUtc,
        SavesPutBackText.Lines(plan),
        SavesPutBackText.Details(plan),
        plan.IsEmpty ? null : PutThemBack);

    public static SavesQuestion Question(RecoveryChoice choice) => choice == RecoveryChoice.Finish
        ? new("Finish putting them back", null, ["The saves that hadn't gone back yet go back now.", MadeSince], [], "Finish it")
        : new(BeforeTitle, null, ["Your saves go back to how they were before you started.", MadeSince], [], PutThemBack);

    /// <summary>What the banner says while it runs.</summary>
    public static string Running(bool isUndo) => isUndo ? "Putting back the saves you had before" : "Putting your saves back";

    public static string Done(SavesPutBackPlan done) =>
        $"{(done.IsUndo ? "Your saves are as they were before." : "Your saves are back.")}{Kept(done)} You can undo it in History.";

    public static string Settled(RecoveryChoice choice, SavesPutBackPlan done) =>
        $"{(choice == RecoveryChoice.Finish ? "Your saves are all back." : "Your saves are as they were before.")}{Kept(done)}";

    private static string Kept(SavesPutBackPlan done) =>
        done.SavedSince.Count(file => SaveGames.IsSave(file.Path)) is > 0 and var kept ? $" {Counted.Of(kept, "save")} you've made since then {(kept == 1 ? "was" : "were")} left as {(kept == 1 ? "it is" : "they are")}." : string.Empty;
}
