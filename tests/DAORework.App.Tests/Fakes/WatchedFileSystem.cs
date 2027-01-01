using System.Diagnostics;
using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using Avalonia.Threading;

namespace DAORework.App.Tests.Fakes;

/// <summary>
/// A made-up disk that, while <see cref="Watching"/>, notes the window's code that reached a file on the window's thread
/// (ADR-0061). Every file, folder and stream is reached through one of the members below.
/// </summary>
public sealed class WatchedFileSystem : MockFileSystem
{
    private readonly HashSet<string> _onWindowThread = new(StringComparer.Ordinal);
    private Thread? _windowThread;

    /// <summary>
    /// Gets or sets a value indicating whether file use is noted. Turning it on, from a test on the window's thread,
    /// remembers that thread. Asking Avalonia instead (<c>Dispatcher.UIThread</c>) from a background read would make
    /// that thread the UI thread whenever no test owns one, and the next test would fail to start (#336).
    /// </summary>
    public bool Watching
    {
        get
        {
            return _windowThread is not null;
        }

        set
        {
            // The sync context is read, not the dispatcher, so this check can't take the UI thread either.
            if (value && SynchronizationContext.Current is not AvaloniaSynchronizationContext)
            {
                throw new InvalidOperationException("Turn watching on from the test itself, on the window's thread.");
            }

            _windowThread = value ? Thread.CurrentThread : null;
        }
    }

    /// <summary>Gets the methods of the window's code that reached a file on its thread while watched, by name.</summary>
    public IReadOnlyCollection<string> OnWindowThread => _onWindowThread;

    public override IFile File => Note(base.File);

    /// <summary>Gets or sets what happens before a folder's files are listed: a wait, or a folder that can't be read.</summary>
    public Action<string>? BeforeListing { get; set; }

    public override IDirectory Directory => Note(BeforeListing is { } before ? new Listing(this, before) : base.Directory);

    public override IFileInfoFactory FileInfo => Note(base.FileInfo);

    public override IDirectoryInfoFactory DirectoryInfo => Note(base.DirectoryInfo);

    public override IFileStreamFactory FileStream => Note(base.FileStream);

    private T Note<T>(T member)
    {
        if (_windowThread == Thread.CurrentThread)
        {
            _onWindowThread.Add(WindowCode());
        }

        return member;
    }

    // The nearest of the window's own methods: an async method shows as its state machine, named after the method.
    private static string WindowCode() =>
        new StackTrace().GetFrames()
            .Select(f => f.GetMethod()?.DeclaringType?.FullName)
            .FirstOrDefault(t => t?.StartsWith("DAORework.App.", StringComparison.Ordinal) == true && !t.StartsWith("DAORework.App.Tests", StringComparison.Ordinal))
            ?? "somewhere outside the window's code";

    private sealed class Listing(WatchedFileSystem disk, Action<string> before) : MockDirectory(disk, disk.Path.GetTempPath())
    {
        public override IEnumerable<string> EnumerateFiles(string path, string searchPattern, SearchOption searchOption)
        {
            before(path);
            return base.EnumerateFiles(path, searchPattern, searchOption);
        }
    }
}
