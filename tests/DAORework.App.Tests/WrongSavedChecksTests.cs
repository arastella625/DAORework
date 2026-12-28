using System.IO.Abstractions.TestingHelpers;
using Avalonia.Headless.XUnit;
using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Infrastructure.Mods;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;
using static DAORework.App.Tests.FixesScreenTests;

namespace DAORework.App.Tests;

/// <summary>What reading files again does to the window (ADR-0062 §3): a wrong saved check is put right, and the window is locked meanwhile.</summary>
public sealed class WrongSavedChecksTests
{
    private static readonly string _release = MockUnixSupport.Path(@"C:\Users\Me\Downloads\dxvk-2.3.zip");

    /// <summary>The card said another tool's file was there, with no way to turn DXVK off, on every start.</summary>
    [AvaloniaFact]
    public async Task DxvksOwnFile_WithAWrongCheck_StillHasItsSwitch()
    {
        using var host = new AppTestHost();
        host.FileSystem.AddFile(_release, new MockFileData(FixFixtures.DxvkRelease("2.3")));
        var (window, viewModel) = await OpenFixesTabAsync(host, FixFixtures.Executable());
        viewModel.Fixes.Change.InstallDxvkCommand.Execute(null);
        host.Picker.Enqueue(_release);
        await viewModel.Fixes.Change.Setup.ChooseCommand.ExecuteAsync(null);
        await viewModel.Fixes.Change.ApplyCommand.ExecuteAsync(null);
        var dll = Path.Combine(AppTestHost.InstallDirectory, "bin_ship", "d3d9.dll");
        var placed = host.FileSystem.File.ReadAllBytes(dll);
        var other = placed.ToArray();
        other[^1] ^= 0xFF;
        var written = host.Clock.GetUtcNow().UtcDateTime.AddHours(-1);

        await PutAsync(other);
        Assert.True(viewModel.Fixes.Switches.DxvkIsAnothers);
        await PutAsync(placed); // The same size and time, so its check is the other's.

        Assert.False(viewModel.Fixes.Switches.DxvkIsAnothers);
        Assert.True(Visible(window, "RemoveDxvkButton"));

        async Task PutAsync(byte[] bytes)
        {
            host.FileSystem.File.WriteAllBytes(dll, bytes);
            host.FileSystem.File.SetLastWriteTimeUtc(dll, written);
            await viewModel.Fixes.Status.RefreshAsync(TestContext.Current.CancellationToken);
            await viewModel.Fixes.Reading;
            window.UpdateLayout();
        }
    }

    /// <summary>A mod turned on while the removal read its files stayed in the game, and dropped out of the record.</summary>
    [AvaloniaFact]
    public async Task RemovingAMod_LocksTheWindow_WhileItsFilesAreReadAgain()
    {
        var held = new HeldHashes();
        using var host = new AppTestHost(services => services.Replace(ServiceDescriptor.Singleton<IFreshHashes>(sp =>
        {
            held.Inner = sp.GetRequiredService<RememberedHashes>();
            return held;
        })));
        var scenario = new ModsTabScenario(host);
        var (_, viewModel) = await scenario.OpenAsync();
        await scenario.ImportHairPackAsync(viewModel);
        await scenario.ActivateHairPackAsync(viewModel);
        var remove = viewModel.ModsTab.RemoveMod;
        await remove.PlanRemoveCommand.ExecuteAsync(Assert.Single(viewModel.Library.Mods));
        var goOn = new TaskCompletionSource();
        held.Until = goOn.Task;

        var removing = remove.RemoveCommand.ExecuteAsync(null);
        await HomeScenario.UntilAsync(() => held.Asked);
        Assert.True(viewModel.Change.IsRunning);

        goOn.SetResult();
        await removing;
        Assert.False(remove.IsError, remove.StatusMessage);
        Assert.False(viewModel.Change.IsRunning);
        Assert.Empty(viewModel.Library.Mods);
        Assert.Empty(scenario.DeployedHair());
    }

    private sealed class HeldHashes : IFreshHashes
    {
        public RememberedHashes? Inner { get; set; }

        public Task? Until { get; set; }

        public bool Asked { get; private set; }

        public async Task<Result<IReadOnlyDictionary<string, string>>> ReadAgainAsync(string folder, IReadOnlyList<string> relativePaths, CancellationToken cancellationToken = default)
        {
            if (Until is { } until)
            {
                Asked = true;
                await until;
            }

            return await Inner!.ReadAgainAsync(folder, relativePaths, cancellationToken);
        }
    }
}
