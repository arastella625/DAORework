using Avalonia.Headless.XUnit;
using DAORework.App.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DAORework.App.Tests;

/// <summary>What the footer says the window is working on (P2.6-45), now that the game is checked unasked (ADR-0050 §1).</summary>
public sealed class WorkingLineTests
{
    [AvaloniaFact]
    public void WhatThePlayerAskedFor_IsSaidOverABackgroundCheck()
    {
        using var host = new AppTestHost();
        var line = new WorkingLine(host.Resolve<ChangeInProgress>());
        var preview = new Page();
        var check = new Page();
        line.Watch(preview, "Working out the preview");
        line.Watch(check, "Checking your game", background: true); // Watched last, as the window does.

        check.IsBusy = true;
        Assert.Equal("Checking your game", line.Text);

        preview.IsBusy = true;
        Assert.Equal("Working out the preview", line.Text);

        preview.IsBusy = false;
        Assert.Equal("Checking your game", line.Text);

        check.IsBusy = false;
        Assert.False(line.IsWorking);
    }

    private sealed class Page() : PageViewModel(NullLogger.Instance);
}
