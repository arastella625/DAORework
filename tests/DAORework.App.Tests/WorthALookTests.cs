using DAORework.App.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DAORework.App.Tests;

/// <summary><i>Worth a look</i> on Home (ADR-0050 §1, P2.10-06).</summary>
public sealed class WorthALookTests
{
    [Fact]
    public void TheChecksSteps_ComeFirst_AndNoMoreThanThreeShow()
    {
        var check = new NextStepsViewModel(null!, null!, null!, NullLogger<NextStepsViewModel>.Instance);
        var worth = new WorthALookViewModel(check);

        foreach (var kind in new[] { NextStepKind.ChooseGameDocumentsFolder, NextStepKind.ApplyLargeAddressAware, NextStepKind.InstallDxvk, NextStepKind.MoveFromVortex })
        {
            check.Steps.Add(new NextStep(kind, kind.ToString(), "Why.", "Go"));
        }

        Assert.Equal(WorthALookViewModel.MaxShown, worth.Steps.Count);
        Assert.Equal([NextStepKind.ChooseGameDocumentsFolder, NextStepKind.ApplyLargeAddressAware, NextStepKind.InstallDxvk], worth.Steps.Select(s => s.Kind));
        Assert.True(worth.HasContent);

        check.Clear();

        Assert.Empty(worth.Steps);
        Assert.False(worth.HasContent);
    }
}
