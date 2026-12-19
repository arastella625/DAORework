using System.Collections.Specialized;
using DAORework.App.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DAORework.App.Tests;

/// <summary><i>Worth a look</i> on Home (ADR-0050 §1, P2.10-06).</summary>
public sealed class WorthALookTests
{
    private readonly NextStepsViewModel _check = new(null!, null!, null!, NullLogger<NextStepsViewModel>.Instance);

    [Fact]
    public void TheChecksSteps_ComeFirst_ThenDownloads_ThenFindTheProblemMod_AndNoMoreThanThreeShow()
    {
        var steps = WorthALookViewModel.Compose([Step(NextStepKind.InstallDxvk)], "2 new mods in your downloads", modsOn: true);

        Assert.Equal([NextStepKind.InstallDxvk, NextStepKind.SeeNewDownloads, NextStepKind.FindProblemMod], steps.Select(s => s.Kind));
        Assert.Equal("2 new mods in your downloads", steps[1].Title);
        Assert.Equal(
            [NextStepKind.ApplyLargeAddressAware, NextStepKind.InstallDxvk, NextStepKind.SeeNewDownloads],
            WorthALookViewModel.Compose([Step(NextStepKind.ApplyLargeAddressAware), Step(NextStepKind.InstallDxvk)], "1 new mod in your downloads", modsOn: true).Select(s => s.Kind));
        Assert.Empty(WorthALookViewModel.Compose([], null, modsOn: false));
    }

    [Fact]
    public void EveryStepTheCheckFinds_Shows_SoAWarningIsNeverCut()
    {
        var worth = new WorthALookViewModel(_check);

        foreach (var kind in new[] { NextStepKind.ChooseGameDocumentsFolder, NextStepKind.ApplyLargeAddressAware, NextStepKind.InstallDxvk, NextStepKind.MoveFromVortex })
        {
            _check.Steps.Add(Step(kind));
        }

        Assert.Equal(4, worth.Steps.Count);
        Assert.Equal(NextStepKind.MoveFromVortex, worth.Steps[3].Kind);
        Assert.Equal(4, WorthALookViewModel.Compose([.. _check.Steps], "2 new mods in your downloads", modsOn: true).Count);
        Assert.True(worth.HasContent);

        _check.Clear();

        Assert.Empty(worth.Steps);
        Assert.False(worth.HasContent);
    }

    [Fact]
    public void WhileTheCheckRunsAgain_TheListHoldsStill_AndFillsOnceWhenItEnds()
    {
        var worth = new WorthALookViewModel(_check);
        _check.Steps.Add(Step(NextStepKind.InstallDxvk));
        var resets = 0;
        worth.Steps.CollectionChanged += (_, e) => resets += e.Action == NotifyCollectionChangedAction.Reset ? 1 : 0;

        _check.IsBusy = true;
        _check.Clear();
        _check.Steps.Add(Step(NextStepKind.InstallDxvk));
        _check.Steps.Add(Step(NextStepKind.ApplyLargeAddressAware));

        Assert.Equal([NextStepKind.InstallDxvk], worth.Steps.Select(s => s.Kind));
        _check.IsBusy = false;
        Assert.Equal([NextStepKind.InstallDxvk, NextStepKind.ApplyLargeAddressAware], worth.Steps.Select(s => s.Kind));
        Assert.Equal(1, resets);
    }

    [Fact]
    public void TheSameSteps_AreLeftInPlace_SoAButtonKeepsItsFocus()
    {
        var worth = new WorthALookViewModel(_check);
        _check.Steps.Add(Step(NextStepKind.InstallDxvk));
        var changes = 0;
        worth.Steps.CollectionChanged += (_, _) => changes++;

        _check.HasContent = !_check.HasContent;
        _check.IsBusy = true;
        _check.IsBusy = false;

        Assert.Equal(0, changes);
    }

    [Fact]
    public void AnError_ShowsBesideTheSteps_ButTheAllClearOnlyWithNone()
    {
        var worth = new WorthALookViewModel(_check);
        _check.Steps.Add(Step(NextStepKind.InstallDxvk));

        (_check.StatusMessage, _check.IsError) = ("Nothing else needs you.", false);
        Assert.False(worth.ShowsStatus);
        _check.IsError = true;
        Assert.True(worth.ShowsStatus);

        _check.IsError = false;
        _check.Steps.Clear();
        Assert.True(worth.ShowsStatus);
        Assert.True(worth.HasContent);
        _check.StatusMessage = string.Empty;
        Assert.False(worth.HasContent); // A message that faded leaves no card with only its heading.
    }

    private static NextStep Step(NextStepKind kind) => new(kind, kind.ToString(), "Why.", "Go");
}
