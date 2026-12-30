using System.IO.Abstractions.TestingHelpers;
using Avalonia.Controls;
using Avalonia.Threading;
using DAORework.App.ViewModels;
using DAORework.App.Views;
using DAORework.Core.Common;
using Xunit;
using static DAORework.App.Tests.HomeScenario;

namespace DAORework.App.Tests;

/// <summary>
/// Saves with one backup of three saves, after which the player saved over the quick save and slot 1, deleted slot 2 and
/// made slot 9, and how the tests ask for the backup's saves back.
/// </summary>
internal sealed class SavesPutBackScenario(AppTestHost host)
{
    public const string Old = "the backup's";
    public const string New = "played since";

    private const int SavesEach = 25;
    private const int AsksBeforeTheFirstFile = 2; // At the click, and before the note.

    private readonly string _saves = Path.Combine(GamePaths.CharactersDirectory(GamePaths.DefaultDocumentsDirectory(host.KnownFolders.MyDocuments)), "Aeducan", "Saves");

    /// <summary>Gets what each save holds, by its folder.</summary>
    public IReadOnlyDictionary<string, string> Saves => host.FileSystem.AllFiles
        .Where(path => path.StartsWith(_saves, StringComparison.Ordinal) && path.EndsWith(".das", StringComparison.Ordinal))
        .ToDictionary(path => Path.GetFileNameWithoutExtension(path), host.FileSystem.File.ReadAllText);

    public static Dictionary<string, string> Before { get; } = new() { ["QuickSave"] = New, ["Slot_1"] = New, ["Slot_9"] = New };

    public static Dictionary<string, string> After { get; } = new() { ["QuickSave"] = Old, ["Slot_1"] = Old, ["Slot_2"] = Old, ["Slot_9"] = New };

    /// <summary>Opens Saves; each of <paramref name="alsoPlayed"/> is a character with many saves, all played over since.</summary>
    public async Task<(MainWindow Window, MainWindowViewModel ViewModel)> OpenAsync(params string[] alsoPlayed)
    {
        var (window, viewModel) = await new ModsTabScenario(host).OpenAsync();
        Save("QuickSave", Old);
        Save("Slot_1", Old);
        Save("Slot_2", Old);
        Play(alsoPlayed, Old);
        viewModel.SelectedPage = MainWindowViewModel.SavesPage;
        await PageReadAsync(window, viewModel);
        await viewModel.Saves.RefreshCommand.ExecuteAsync(null);
        await viewModel.Saves.BackUpCommand.ExecuteAsync(null);
        Save("QuickSave", New);
        Save("Slot_1", New);
        Save("Slot_9", New);
        Play(alsoPlayed, New);
        host.FileSystem.Directory.Delete(Path.Combine(_saves, "Slot_2"), recursive: true);
        await viewModel.Saves.RefreshCommand.ExecuteAsync(null);
        await PageReadAsync(window, viewModel);
        return (window, viewModel);
    }

    public void Save(string slot, string content) => host.FileSystem.AddFile(Path.Combine(_saves, slot, slot + ".das"), new MockFileData(content));

    public void Remove(string slot) => host.FileSystem.Directory.Delete(Path.Combine(_saves, slot), recursive: true);

    /// <summary>Presses <i>Put these saves back</i> on the oldest backup, and waits for its sheet.</summary>
    public static async Task AskAsync(Window window, MainWindowViewModel viewModel)
    {
        await PressAsync(window, RowButtons(window, "PutBack")[^1], () => viewModel.Saves.PutBack is { Question: not null, IsBusy: false });
        Settle(window);
    }

    /// <summary>Agrees on the sheet, and waits until it's done or has said why not.</summary>
    public static async Task AgreeAsync(Window window, MainWindowViewModel viewModel)
    {
        var putBack = viewModel.Saves.PutBack;
        await PressAsync(window, "ConfirmPutBackButton", () => !putBack.IsBusy && !viewModel.Change.IsRunning && putBack.StatusMessage.Length > 0);
        Settle(window);
    }

    /// <summary>Puts the backup's saves back, but the game opens once <paramref name="files"/> of them are in place.</summary>
    public async Task StopAfterAsync(Window window, MainWindowViewModel viewModel, int files)
    {
        await AskAsync(window, viewModel);
        host.Game.ClosedFor = AsksBeforeTheFirstFile + files;
        await AgreeAsync(window, viewModel);
        host.Game.ClosedFor = null;
        Assert.True(viewModel.Saves.History.IsUnfinished);
    }

    public static List<Button> RowButtons(Window window, string style) =>
        [.. Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(window).OfType<Button>().Where(b => b.Classes.Contains(style) && b.IsEffectivelyVisible)];

    public static void Settle(Window window)
    {
        for (var i = 0; i < 2; i++)
        {
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
        }
    }

    /// <summary>Waits for the read of the saves that showing the page starts in the background, so no read but the test's own is running.</summary>
    public static async Task PageReadAsync(Window window, MainWindowViewModel viewModel)
    {
        Settle(window);
        await UntilAsync(() => !viewModel.Saves.RefreshCommand.IsRunning);
        Settle(window);
    }

    private void Play(IEnumerable<string> characters, string content)
    {
        foreach (var path in characters.SelectMany(_ => Enumerable.Range(1, SavesEach), (name, slot) => Path.Combine(_saves, "..", "..", name, "Saves", $"Slot_{slot}", $"Slot_{slot}.das")))
        {
            host.FileSystem.AddFile(Path.GetFullPath(path), new MockFileData(content));
        }
    }
}
