using System.IO.Abstractions;
using System.Text.Json;
using DAORework.Application.Common;
using DAORework.Application.Documents;
using DAORework.Core.Mods.Backups;
using DAORework.Core.Mods.Planning;
using DAORework.Infrastructure.Persistence;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DAORework.Infrastructure.Mods;

/// <summary>
/// The name a folder's record, backups and other notes are kept under: the <see cref="DocumentsKey"/> of the folder its path
/// finally reaches, so a folder and a link to it share them (ADR-0012, amended). Before that the name came from the path as
/// written, so what is still under that name is carried over the first time it's asked for. Nothing in use is ever replaced:
/// when both names are in use, each path keeps its own, as before, until one has no mods on and no search under way.
/// When the real folder has moved and the link leads to its new place, or is gone, the record moves on with it.
/// </summary>
public sealed class FolderRecordKeys
{
    private const string RecordSuffix = ".json";
    private const string JournalSuffix = ".journal.json";

    private readonly IFileSystem _fileSystem;
    private readonly DaoReworkOptions _options;
    private readonly ILogger<FolderRecordKeys> _logger;
    private readonly RememberedLinks _links;
    private readonly Lock _carrying = new();

    public FolderRecordKeys(IFileSystem fileSystem, IOptions<DaoReworkOptions> options, ILogger<FolderRecordKeys> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        _fileSystem = fileSystem;
        _options = options.Value;
        _logger = logger;
        _links = new RememberedLinks(fileSystem, _options.FolderLinksDirectory, logger);
    }

    public string For(string folder)
    {
        var written = DocumentsKey.For(folder);
        var realPath = RealPath(folder);
        var real = DocumentsKey.For(realPath);
        if (written == real && !_links.Has(written))
        {
            return real;
        }

        lock (_carrying)
        {
            if (written != real && !TryCarry(written, real))
            {
                return written;
            }

            return FollowMove(written, real, realPath);
        }
    }

    /// <summary>Carries over what was kept for the folder the link led to before, if that folder is gone: it was moved, and its mods with it.</summary>
    private string FollowMove(string written, string real, string realPath)
    {
        var last = _links.FolderOf(written);
        var lastKey = last is null ? real : DocumentsKey.For(last);
        if (lastKey != real && !_fileSystem.Directory.Exists(last) && !TryCarry(lastKey, real))
        {
            return lastKey;
        }

        if (written == real)
        {
            _links.Forget(written);
        }
        else if (last is null || lastKey != real)
        {
            _links.Remember(written, realPath);
        }

        return real;
    }

    private bool TryCarry(string from, string to)
    {
        if (!TryCarryRecord(from, to))
        {
            return false;
        }

        CarryTheRest(from, to);
        return true;
    }

    private string RealPath(string folder)
    {
        // As in SameFolder: resolving a relative path would depend on the folder DAORework was started from.
        if (!_fileSystem.Path.IsPathRooted(folder))
        {
            return folder;
        }

        try
        {
            return RealFolder.At(_fileSystem, folder);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't follow the links in a folder; its record is looked for under the path as written.");
            return folder;
        }
    }

    /// <summary>Whether the real folder's name is the one to use: false while the record under the written one has to stay there.</summary>
    private bool TryCarryRecord(string written, string real)
    {
        var from = Record(written);
        try
        {
            // An unfinished change is settled where it began, so its journal and its record never part.
            if (_fileSystem.File.Exists(Journal(written)))
            {
                return false;
            }

            if (!IsInUse(written))
            {
                return true;
            }

            if (IsInUse(real))
            {
                _logger.LogWarning("A link to a folder and the folder itself are both in use; each keeps its own record ({Written}, {Real}).", written, real);
                return false;
            }

            // The games played belong to the mods, so they win with them; and first, so a stop in between is made good next time.
            Carry(_options.PlayHistoryDirectory, written, real, RecordSuffix, overwrite: true);
            _fileSystem.File.Move(from, Record(real), overwrite: true);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't carry the record {Written} over to {Real}.", written, real);
            return !_fileSystem.File.Exists(from); // Gone when another DAORework carried it over just now.
        }
    }

    /// <summary>What goes with the record. One that can't move now is tried again next time; one already under the real name stays.</summary>
    private void CarryTheRest(string written, string real)
    {
        try
        {
            Carry(_options.DeploymentsDirectory, written, real, RecordSuffix);
            Carry(_options.PlayHistoryDirectory, written, real, RecordSuffix);
            Carry(_options.ProblemSearchesDirectory, written, real, RecordSuffix);
            Carry(_options.VortexHandoversDirectory, written, real, RecordSuffix);
            Carry(_options.VortexHandoversDirectory, written, real, ".AddIns.xml");
            CarryBackups(written, real);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't carry everything kept under {Written} over to {Real} yet.", written, real);
        }
    }

    private void Carry(string root, string written, string real, string suffix, bool overwrite = false)
    {
        var from = _fileSystem.Path.Combine(root, written + suffix);
        var to = _fileSystem.Path.Combine(root, real + suffix);
        if (_fileSystem.File.Exists(from) && (overwrite || !_fileSystem.File.Exists(to)))
        {
            _fileSystem.File.Move(from, to, overwrite);
        }
    }

    private void CarryBackups(string written, string real)
    {
        var from = _fileSystem.Path.Combine(_options.DeploymentBackupsDirectory, written);
        if (!_fileSystem.Directory.Exists(from))
        {
            return;
        }

        var to = _fileSystem.Path.Combine(_options.DeploymentBackupsDirectory, real);
        _fileSystem.Directory.CreateDirectory(to);
        foreach (var backup in _fileSystem.Directory.GetDirectories(from))
        {
            var target = _fileSystem.Path.Combine(to, _fileSystem.Path.GetFileName(backup));
            if (!_fileSystem.Directory.Exists(target))
            {
                _fileSystem.Directory.Move(backup, target);
            }
        }

        if (!_fileSystem.Directory.EnumerateFileSystemEntries(from).Any())
        {
            _fileSystem.Directory.Delete(from);
        }
    }

    /// <summary>
    /// Whether anything depends on the record under this name: mods that are on, or a search for the problem mod, which may have
    /// turned them all off and ends by putting them back. A record that can't be read counts, as it may be all that says which
    /// files are DAORework's. A search without a record is only one whose record has gone over already.
    /// </summary>
    private bool IsInUse(string key)
    {
        if (_fileSystem.File.Exists(Journal(key)))
        {
            return true;
        }

        if (!_fileSystem.File.Exists(Record(key)))
        {
            return false;
        }

        if (_fileSystem.File.Exists(_fileSystem.Path.Combine(_options.ProblemSearchesDirectory, key + RecordSuffix)))
        {
            return true;
        }

        try
        {
            var record = JsonSerializer.Deserialize<DeploymentRecord>(_fileSystem.File.ReadAllText(Record(key)), JsonDefaults.Options);
            return record is not { ActiveModIds.Count: 0, Files.Count: 0, AddedAddIns.Count: 0 };
        }
        catch (JsonException exception)
        {
            _logger.LogWarning(exception, "The record {Key} can't be read, so it is left where it is.", key);
            return true;
        }
    }

    private string Record(string key) => _fileSystem.Path.Combine(_options.DeploymentsDirectory, key + RecordSuffix);

    private string Journal(string key) => _fileSystem.Path.Combine(_options.DeploymentsDirectory, key + JournalSuffix);
}
