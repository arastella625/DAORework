using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Preferences;

namespace DAORework.App.Tests.Fakes;

/// <summary>Preferences in memory, whose reads and saves a test can hold back, or that can't be read.</summary>
internal sealed class HeldPreferencesStore : IPreferencesStore
{
    private readonly TaskCompletionSource _readBegan = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public AppPreferences Saved { get; set; } = new();

    public bool IsUnreadable { get; set; }

    /// <summary>Gets a task that ends once a read has begun.</summary>
    public Task ReadBegan => _readBegan.Task;

    /// <summary>Gets or sets what a read waits for before it answers.</summary>
    public Task Reading { get; set; } = Task.CompletedTask;

    /// <summary>Gets or sets what a save waits for before it is done.</summary>
    public Task Saving { get; set; } = Task.CompletedTask;

    /// <summary>Gets how many saves have begun.</summary>
    public int Saves { get; private set; }

    public async Task<Result<AppPreferences>> LoadAsync(CancellationToken cancellationToken = default)
    {
        var read = IsUnreadable ? Result.Failure<AppPreferences>(new Error(DiagnosticCodes.LookColorInvalid, "Not readable.")) : Result.Success(Saved);
        _readBegan.TrySetResult();
        await Reading; // What was there when it began, however long it takes.
        return read;
    }

    public async Task SaveAsync(AppPreferences preferences, CancellationToken cancellationToken = default)
    {
        Saves++;
        await Saving;
        Saved = preferences;
    }
}
