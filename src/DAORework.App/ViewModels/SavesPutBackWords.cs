using DAORework.Core.Mods.Apply;
using DAORework.Core.Saves;

namespace DAORework.App.ViewModels;

/// <summary>What the sheet asks before saves are put back, undone or settled (ADR-0068 §2, §3), and what is said once done. Pure.</summary>
internal static class SavesPutBackWords
{
    private const string PutThemBack = "Put them back";
    public const string BeforeTitle = "Put back the saves you had before";
    private const string TakeOut = "Remove from History";
    private const string MadeSince = "A save you've made since it stopped stays as it is.";

    public const string Kept = "Your saves stay as they are. You can back them up, and put any backup back.";

    public static SavesQuestion Question(SavesPutBackPlan plan) => new(
        plan.IsUndo ? BeforeTitle : "Put these saves back",
        plan.MadeAtUtc,
        plan is { IsEmpty: true, IsUndo: true } ? [.. SavesPutBackText.Lines(plan), "None of your saves change. Its line in History goes away."] : SavesPutBackText.Lines(plan),
        SavesPutBackText.Details(plan),
        !plan.HasSomethingToDo ? null : plan.IsEmpty ? TakeOut : PutThemBack);

    public static SavesQuestion Question(RecoveryChoice choice) => choice == RecoveryChoice.Finish
        ? new("Finish putting them back", null, ["The saves that hadn't gone back yet go back now.", MadeSince], [], "Finish it")
        : new(BeforeTitle, null, ["Your saves go back to how they were before you started.", MadeSince], [], PutThemBack);

    public static SavesQuestion Question(SavesStuck stuck) => new(
        "Keep your saves as they are",
        null,
        ["None of your saves change.", "After that, you can back them up and put any backup back, as before."],
        stuck.Details,
        "Keep them");

    /// <summary>What the banner says while it runs.</summary>
    public static string Running(bool isUndo) => isUndo ? "Putting back the saves you had before" : "Putting your saves back";

    public static string Done(SavesPutBackPlan done) => $"{DoneInHistory(done)}{(done.IsEmpty ? string.Empty : " You can undo it in History.")}";

    /// <summary>The same, said in History itself.</summary>
    public static string DoneInHistory(SavesPutBackPlan done) =>
        $"{(done.IsUndo ? "Your saves are as they were before." : "Your saves are back.")}{Since(done)}";

    public static string Settled(RecoveryChoice choice, SavesPutBackPlan done) =>
        done.SavedSince.Count(file => SaveGames.IsSave(file.Path)) is > 0 and var left
            ? $"{(choice == RecoveryChoice.Finish ? "The rest of your saves are back." : "The rest of your saves are as they were before.")} {Counted.Of(left, "save")} in no backup {(left == 1 ? "was" : "were")} left as {(left == 1 ? "it is" : "they are")}."
            : choice == RecoveryChoice.Finish ? "Your saves are all back." : "Your saves are as they were before.";

    private static string Since(SavesPutBackPlan done) =>
        done.SavedSince.Count(file => SaveGames.IsSave(file.Path)) is > 0 and var kept ? $" {Counted.Of(kept, "save")} you've made since then {(kept == 1 ? "was" : "were")} left as {(kept == 1 ? "it is" : "they are")}." : string.Empty;
}
