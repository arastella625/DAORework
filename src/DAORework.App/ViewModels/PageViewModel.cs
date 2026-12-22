using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using DAORework.App.Services;
using DAORework.Core.Common;
using Microsoft.Extensions.Logging;

namespace DAORework.App.ViewModels;

/// <summary>
/// What every page shares: a status line and one guarded way to run a use case. Expected failures arrive as
/// <see cref="Error"/>s and are shown; an unexpected exception is logged and shown, never lost and never a crash.
/// </summary>
public abstract partial class PageViewModel : ObservableObject
{
    // The exception is in the log, which a support bundle carries: its text means nothing to a player.
    private const string Unexpected = "That didn't work, and DAORework doesn't know why. Try again, and if it keeps happening, save a support bundle in Settings.";

    private readonly ILogger _logger;
    private int _shown;

    protected PageViewModel(ILogger logger)
    {
        _logger = logger;
        StatusMessage = string.Empty;
    }

    [ObservableProperty]
    public partial string StatusMessage { get; set; }

    [ObservableProperty]
    public partial bool IsError { get; set; }

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    /// <summary>Gets or sets what runs once the page is busy and before its work starts, so the window can say so first (P2.6-45).</summary>
    public Func<Task>? BeforeWorkAsync { get; set; }

    /// <summary>Gets or sets how long a success message stays before it fades (docs/VOICE.md rule 4).</summary>
    public TimeSpan SuccessFadesAfter { get; set; } = TimeSpan.FromSeconds(6);

    /// <summary>Says what just happened. The message fades after <see cref="SuccessFadesAfter"/>, unless another replaces it first.</summary>
    protected void ReportSuccess(string message)
    {
        Show(message, isError: false);
        if (message.Length > 0)
        {
            _ = FadeAsync(_shown);
        }
    }

    /// <summary>Says how things stand (a count, a verdict, a question awaiting a second click). It stays until replaced.</summary>
    protected void ReportStatus(string message) => Show(message, isError: false);

    /// <summary>Says what went wrong. An error stays until it is dealt with.</summary>
    protected void ReportError(Error error)
    {
        Show(Describe(error), isError: true);
    }

    /// <returns>What <paramref name="error"/> says to the player: what went wrong, what to do, and its code.</returns>
    protected static string Describe(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return string.IsNullOrWhiteSpace(error.Recommendation)
            ? $"{error.Message} ({error.Code})"
            : $"{error.Message} {error.Recommendation} ({error.Code})";
    }

    /// <summary>Says what went wrong when there is no code to give, such as what a batch couldn't do. It stays until dealt with.</summary>
    protected void ReportFailure(string message) => Show(message, isError: true);

    private void Show(string message, bool isError)
    {
        _shown++;
        IsError = isError;
        StatusMessage = message;
    }

    // Clears the message only if it is still the one this fade was started for.
    private async Task FadeAsync(int shown)
    {
        await Task.Delay(SuccessFadesAfter);
        if (shown == _shown)
        {
            StatusMessage = string.Empty;
        }
    }

    protected async Task GuardAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(action);
        var started = Stopwatch.GetTimestamp();
        IsBusy = true;
        try
        {
            if (BeforeWorkAsync is { } before)
            {
                await before();
            }

            await action(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            ReportSuccess("Cancelled.");
        }
        catch (Exception exception)
        {
            LogUnexpected(exception);
            ReportFailure(Unexpected);
        }
        finally
        {
            IsBusy = false;
            LogIfSlow(Stopwatch.GetElapsedTime(started));
        }
    }

    /// <summary>Keeps an exception's details for a support bundle, since its text means nothing to a player.</summary>
    protected void LogUnexpected(Exception exception) => _logger.LogError(exception, "Unexpected error in {ViewModel}", GetType().Name);

    /// <summary>Notes what took a while (P2.6-44), so a real run can be compared with the last.</summary>
    private void LogIfSlow(TimeSpan took)
    {
        if (took > StallWatch.Limit)
        {
            _logger.LogInformation("{ViewModel} took {Milliseconds} ms.", GetType().Name, (long)took.TotalMilliseconds);
        }
    }
}
