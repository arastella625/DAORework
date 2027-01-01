using System.IO.Abstractions;
using System.Text.Json;
using DAORework.Application.Abstractions;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Library;
using DAORework.Core.Mods.Safety;
using DAORework.Infrastructure.Persistence;
using DAORework.Infrastructure.Persistence.Migrations;

namespace DAORework.Infrastructure.Mods;

/// <summary>
/// The library's import pipeline (ADR-0012, ROADMAP P2-07), shared by everything that adds a mod to the library: the
/// source's shape is classified, a wrapped <c>.dazip</c> is unwrapped (its download's readmes and pictures kept beside
/// it, ADR-0049 §2), the mod is named, its files are extracted into a <c>.tmp</c> folder, scanned by the user's
/// antivirus (ADR-0018) and only then renamed into place, and its <c>mod.json</c> is written last. A detection deletes the <c>.tmp</c> folder, so nothing of the mod is kept. A
/// source already in the library is found by its id and not imported again.
/// </summary>
internal sealed class LibraryImporter
{
    public const string MetadataSuffix = ".mod.json";

    private readonly IFileSystem _fileSystem;
    private readonly string _root;
    private readonly TimeProvider _clock;
    private readonly LibraryFileClassifier _classifier;
    private readonly LibraryWordsFiller _words;
    private readonly WrappedDazipUnwrapper _unwrapper;
    private readonly IMalwareScanner? _scanner;

    /// <summary>Imports go through <paramref name="scanner"/>, the antivirus scan; without one, they are recorded as not scanned.</summary>
    public LibraryImporter(IFileSystem fileSystem, string root, TimeProvider clock, IMalwareScanner? scanner = null)
    {
        _scanner = scanner;
        _fileSystem = fileSystem;
        _root = root;
        _clock = clock;
        _classifier = new LibraryFileClassifier(fileSystem, root);
        _words = new LibraryWordsFiller(fileSystem, _classifier);
        _unwrapper = new WrappedDazipUnwrapper(fileSystem, root);
    }

    /// <summary>Imports one opened source, or finds it already in the library.</summary>
    public Task<Result<LibraryImport>> ImportAsync(ModSource source, CancellationToken cancellationToken) =>
        ImportAsync(source, ModOrigin.Download, cancellationToken);

    /// <summary>Imports one opened source with where it came from (ADR-0015); a source already in the library keeps its entry.</summary>
    public Task<Result<LibraryImport>> ImportAsync(ModSource source, ModOrigin origin, CancellationToken cancellationToken)
    {
        _unwrapper.ClearLeftovers();
        return ImportAsync(source, origin, WrappedDazipUnwrapper.Start, extras: null, cancellationToken);
    }

    // extras: the readmes and pictures of the download that wrapped this source, if any.
    private async Task<Result<LibraryImport>> ImportAsync(ModSource source, ModOrigin origin, WrappedDazipUnwrapper.Budget budget, DownloadExtras? extras, CancellationToken cancellationToken)
    {
        var size = SizeCheck(source);
        if (size.IsFailure)
        {
            return Result.Failure<LibraryImport>(size.Error!);
        }

        if (!ArchiveClassifier.Classify(source.Files).TryGetValue(out var shape, out var error))
        {
            return Result.Failure<LibraryImport>(error);
        }

        if (shape.Shape == ArchiveShape.WrappedAddIn)
        {
            return await ImportWrappedAsync(source, shape.InnerDazip!, origin, budget, DownloadExtras.Of(source, shape.InnerDazip!, extras), cancellationToken);
        }

        var described = await DescribeAsync(source, shape.Shape);
        if (!described.TryGetValue(out var mod, out error))
        {
            return Result.Failure<LibraryImport>(error);
        }

        var (name, uid) = mod;
        var id = ModIds.Create(name, source.Sha256);
        var kind = KindOf(shape.Shape, uid, origin);
        if (await ReadAsync(MetadataPath(id), cancellationToken) is { } existing)
        {
            return Result.Success(new LibraryImport(await AddedAgainAsync(existing, kind, source.Download, cancellationToken), AlreadyInLibrary: true));
        }

        var (files, staging) = await ExtractAsync(source, id, cancellationToken);
        var kept = extras is null ? [] : await extras.CopyAsync(_fileSystem, staging, files, cancellationToken);
        var scan = await ScanAsync([.. files.Select(f => (f.RelativePath, f.Kind == ModFileKind.Program)), .. kept.Select(k => (k, false))], staging, cancellationToken);
        if (scan.Status == MalwareScanStatus.ThreatFound)
        {
            _fileSystem.Directory.Delete(staging, recursive: true);
            return Result.Failure<LibraryImport>(new Error(
                DiagnosticCodes.ModSafetyThreatFound,
                $"{source.Name} was not imported: {scan.Detail}",
                "Nothing of it was kept. If you are sure this is a false positive, deal with it in your antivirus, then import again."));
        }

        _fileSystem.Directory.Move(staging, _fileSystem.Path.Combine(_root, id));
        var entry = await _words.WithWordsAsync(
            new LibraryEntry(new LibraryMod(id, name, kind, files, uid), source.Name, source.Sha256, _clock.GetUtcNow()) { Origin = origin, Scan = scan, Download = source.Download },
            kept,
            cancellationToken);
        await AtomicWrite.TextAsync(_fileSystem, MetadataPath(id), JsonSerializer.Serialize(entry, JsonDefaults.Options), cancellationToken);
        return Result.Success(new LibraryImport(entry, AlreadyInLibrary: false));
    }

    /// <summary>
    /// What adding a mod again changes. One added before DAORework knew mods that run inside the game becomes one
    /// (ADR-0033), and the file it was added from this time is the one it says it came from (ADR-0074 §5): one added
    /// before that was saved gets it, and the page's own zip takes the place of the bare <c>.dazip</c> from inside it.
    /// </summary>
    private async Task<LibraryEntry> AddedAgainAsync(LibraryEntry existing, ModKind kind, DownloadedFile? download, CancellationToken cancellationToken)
    {
        var becomesProgram = kind == ModKind.GameProgram && existing.Mod.Kind == ModKind.Override && existing.Origin.Kind == ModOriginKind.Download;
        var entry = existing with
        {
            Mod = becomesProgram ? existing.Mod with { Kind = kind } : existing.Mod,
            Download = download ?? existing.Download,
        };
        if (!becomesProgram && entry.Download == existing.Download)
        {
            return existing;
        }

        await AtomicWrite.TextAsync(_fileSystem, MetadataPath(existing.Mod.Id), JsonSerializer.Serialize(entry, JsonDefaults.Options), cancellationToken);
        return entry;
    }

    /// <summary>A mod.json, read through its migration chain; null when it is missing or an import never finished.</summary>
    public async Task<LibraryEntry?> ReadAsync(string metadata, CancellationToken cancellationToken)
    {
        if (!_fileSystem.File.Exists(metadata))
        {
            return null;
        }

        // A metadata file that does not parse is an import that never finished; importing again replaces it. One from
        // a newer build is refused instead (InvalidDataException), so it is never replaced.
        try
        {
            var entry = await MigratingJsonFile.ReadAsync<LibraryEntry>(_fileSystem, metadata, MigrationChains.LibraryEntries, cancellationToken);
            return entry is null ? null : await _words.FillAsync(await _classifier.ClassifyUnclassifiedAsync(entry, metadata, cancellationToken), metadata, cancellationToken);
        }
        catch (InvalidDataException exception) when (exception.InnerException is JsonException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Only a download is a mod that runs inside the game: files adopted from override stay override files (ADR-0033 §1).</summary>
    private static ModKind KindOf(ArchiveShape shape, string? uid, ModOrigin origin)
    {
        if (uid is not null)
        {
            return ModKind.AddIn;
        }

        return shape == ArchiveShape.GameProgram && origin.Kind == ModOriginKind.Download ? ModKind.GameProgram : ModKind.Override;
    }

    /// <summary>Imports the <c>.dazip</c> a download wraps, within what is left of the import's budget.</summary>
    private async Task<Result<LibraryImport>> ImportWrappedAsync(ModSource outer, string dazip, ModOrigin origin, WrappedDazipUnwrapper.Budget budget, DownloadExtras? extras, CancellationToken cancellationToken)
    {
        if (!(await _unwrapper.OpenAsync(outer, dazip, budget, cancellationToken)).TryGetValue(out var opened, out var error))
        {
            return Result.Failure<LibraryImport>(error);
        }

        using var inner = opened.Inner;
        return await ImportAsync(inner, origin, opened.Left, extras, cancellationToken);
    }

    private static async Task<string> ReadTextAsync(ModSource source, string file)
    {
        var actual = source.Files.First(f => f.Equals(file, StringComparison.OrdinalIgnoreCase));
        using var reader = new StreamReader(source.Open(actual));
        return await reader.ReadToEndAsync();
    }

    /// <summary>Finds the mod's name, and its UID when it is an add-in.</summary>
    private static async Task<Result<(string Name, string? Uid)>> DescribeAsync(ModSource source, ArchiveShape shape)
    {
        if (shape != ArchiveShape.AddIn)
        {
            return Result.Success<(string Name, string? Uid)>((ModIds.NameFromFileName(source.Stem), null));
        }

        return AddInManifest.Parse(await ReadTextAsync(source, "Manifest.xml")).TryGetValue(out var manifest, out var error)
            ? Result.Success<(string Name, string? Uid)>((manifest.Name, manifest.Uid))
            : Result.Failure<(string Name, string? Uid)>(error);
    }

    /// <summary>The extracted files and the <c>.tmp</c> folder holding them, not yet renamed into place.</summary>
    private async Task<(List<LibraryModFile> Files, string Staging)> ExtractAsync(ModSource source, string id, CancellationToken cancellationToken)
    {
        var folder = _fileSystem.Path.Combine(_root, id);
        var staging = folder + ".tmp";
        foreach (var leftover in new[] { staging, folder }.Where(_fileSystem.Directory.Exists))
        {
            _fileSystem.Directory.Delete(leftover, recursive: true);
        }

        var files = new List<LibraryModFile>();
        await source.CopyEachAsync(
            async (file, input) =>
            {
                var target = _fileSystem.Path.Combine(staging, file.Replace('/', _fileSystem.Path.DirectorySeparatorChar));
                _fileSystem.Directory.CreateDirectory(_fileSystem.Path.GetDirectoryName(target)!);
                var (sha, size) = await FileHashes.WriteAsync(_fileSystem, input, target, cancellationToken);
                files.Add(new LibraryModFile(file, size, sha) { Kind = await _classifier.ClassifyAsync(target, file, cancellationToken) });
            },
            cancellationToken);
        return (files.OrderBy(f => f.RelativePath, StringComparer.Ordinal).ToList(), staging);
    }

    /// <summary>Scans every file in <paramref name="staging"/>: the mod's own, and the download's extras kept beside it.</summary>
    private Task<MalwareScan> ScanAsync(List<(string RelativePath, bool IsProgram)> files, string staging, CancellationToken cancellationToken) =>
        _scanner is null
            ? Task.FromResult(new MalwareScan(MalwareScanStatus.NotScanned, "No antivirus scan was set up."))
            : _scanner.ScanAsync(
                files.Select(f => new ScanTarget(f.RelativePath, _fileSystem.Path.Combine(staging, f.RelativePath.Replace('/', _fileSystem.Path.DirectorySeparatorChar)), f.IsProgram)).ToList(),
                cancellationToken);

    private string MetadataPath(string id) => _fileSystem.Path.Combine(_root, id + MetadataSuffix);

    /// <summary>
    /// Refuses a source over the library's limits before anything is read from it, a wrapping download included. Sizes
    /// that add up past what a number holds come from a damaged or made-up archive.
    /// </summary>
    private static Result SizeCheck(ModSource source)
    {
        long bytes;
        try
        {
            bytes = source.TotalBytes;
        }
        catch (OverflowException)
        {
            return TooBig($"{source.Name} says it holds more than any mod DAORework accepts.");
        }

        return source.Files.Count > FolderModLibrary.MaxFiles || bytes > FolderModLibrary.MaxBytes
            ? TooBig($"{source.Name} holds {source.Files.Count} files, {new ByteSize(bytes)} in all: more than any mod DAORework accepts.")
            : Result.Success();
    }

    private static Result TooBig(string message) => Result.Failure(new Error(DiagnosticCodes.ModImportInvalid, message));
}
