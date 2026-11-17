using System.IO.Abstractions;
using System.Security.Cryptography;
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
/// source's shape is classified, a wrapped <c>.dazip</c> is unwrapped, the mod is named, its files are extracted into a
/// <c>.tmp</c> folder, scanned by the user's antivirus (ADR-0018) and only then renamed into place, and its
/// <c>mod.json</c> is written last. A detection deletes the <c>.tmp</c> folder, so nothing of the mod is kept. A
/// source already in the library is found by its id and not imported again.
/// </summary>
internal sealed class LibraryImporter
{
    // TODO: Update this as seen fit. This is an example inner byte limit: tune against supported mod size and disk usage? Let user set limit?
    // Maximum temprorary archive bytes across all wrapper layers on an import, for now 10GB seemed reasonable enough?
    private const long MaxEmbeddedArchiveBytes = 10L * 1024 * 1024 * 1024;

    // Allows for a structure like Outer.dazip --> inner1.dazip --> inner2.dazip --> actual.dazip
    // TODO: Adjust as seen fit. May just want it to be 2, not sure how many valid mods have a ton of depth.
    private const int MaxWrapperDepth = 3;

    public const string MetadataSuffix = ".mod.json";

    private readonly IFileSystem _fileSystem;
    private readonly string _root;
    private readonly TimeProvider _clock;
    private readonly LibraryFileClassifier _classifier;
    private readonly LibraryWordsFiller _words;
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
    }

    /// <summary>Imports one opened source, or finds it already in the library.</summary>
    public Task<Result<LibraryImport>> ImportAsync(ModSource source, CancellationToken cancellationToken) =>
        ImportAsync(source, ModOrigin.Download, cancellationToken);

    /// <summary>Imports one opened source with where it came from (ADR-0015); a source already in the library keeps its entry.</summary>
    public async Task<Result<LibraryImport>> ImportAsync(ModSource source, ModOrigin origin, CancellationToken cancellationToken) =>
        await ImportCoreAsync(source, origin, wrapperDepth: 0, remainingArchiveBytes: MaxEmbeddedArchiveBytes, cancellationToken);

    private async Task<Result<LibraryImport>> ImportCoreAsync(ModSource source, ModOrigin origin, int wrapperDepth, long remainingArchiveBytes, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var validation = ValidateSource(source);
        if (validation.IsFailure)
        {
            return Result.Failure<LibraryImport>(validation.Error!);
        }

        if (!ArchiveClassifier.Classify(source.Files).TryGetValue(out var shape, out var error))
        {
            return Result.Failure<LibraryImport>(error);
        }

        if (shape.Shape == ArchiveShape.WrappedAddIn)
        {
            if (wrapperDepth >= MaxWrapperDepth)
            {
                return Result.Failure<LibraryImport>(new Error(DiagnosticCodes.ModImportInvalid, $"The archive exceeds the maximum of {MaxWrapperDepth} " + "wrapper layers. Extract the DAZIP and import it directly."));
            }

            var unwrapped = await UnwrapAsync(source, shape.InnerDazip!, remainingArchiveBytes, cancellationToken);

            using var inner = unwrapped.Source;
            return await ImportCoreAsync(inner, origin, wrapperDepth + 1, remainingArchiveBytes - unwrapped.Bytes, cancellationToken);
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
            return Result.Success(new LibraryImport(await RecognisedAgainAsync(existing, kind, cancellationToken), AlreadyInLibrary: true));
        }

        var (files, staging) = await ExtractAsync(source, id, cancellationToken);
        var scan = await ScanAsync(files, staging, cancellationToken);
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
            new LibraryEntry(new LibraryMod(id, name, kind, files, uid), source.Name, source.Sha256, _clock.GetUtcNow()) { Origin = origin, Scan = scan },
            cancellationToken);
        await AtomicWrite.TextAsync(_fileSystem, MetadataPath(id), JsonSerializer.Serialize(entry, JsonDefaults.Options), cancellationToken);
        return Result.Success(new LibraryImport(entry, AlreadyInLibrary: false));
    }

    /// <summary>A mod added before DAORework knew mods that run inside the game becomes one when it is added again (ADR-0033).</summary>
    private async Task<LibraryEntry> RecognisedAgainAsync(LibraryEntry existing, ModKind kind, CancellationToken cancellationToken)
    {
        if (kind != ModKind.GameProgram || existing.Mod.Kind != ModKind.Override || existing.Origin.Kind != ModOriginKind.Download)
        {
            return existing;
        }

        var entry = existing with { Mod = existing.Mod with { Kind = kind } };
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

    private async Task<(ZipModSource Source, long Bytes)> UnwrapAsync(ModSource outer, string dazip, long maxBytes, CancellationToken cancellationToken)
    {
        var tempDirectory = _fileSystem.Path.Combine(_root, ".import-temp");
        _fileSystem.Directory.CreateDirectory(tempDirectory);

        var tempPath = _fileSystem.Path.Combine(tempDirectory, $"{Guid.NewGuid():N}.tmp");

        var temporary = _fileSystem.FileStream.New(
            tempPath,
            FileMode.CreateNew,
            FileAccess.ReadWrite,
            FileShare.None,
            bufferSize: 81920,
            options: FileOptions.Asynchronous | FileOptions.DeleteOnClose);

        var ownershipTransferred = false;

        try
        {
            await using (var input = outer.Open(dazip))
            {
                await BoundedStreamCopy.CopyAsync(input, temporary, maxBytes, cancellationToken);
            }

            await temporary.FlushAsync(cancellationToken);
            var bytes = temporary.Length;

            // Hash the embedded DAZIP, then rewind for ZipArchive
            temporary.Position = 0;
            var sha = Convert.ToHexStringLower(await SHA256.HashDataAsync(temporary, cancellationToken));

            temporary.Position = 0;

            var inner = new ZipModSource(dazip[(dazip.LastIndexOf('/') + 1)..], sha, temporary);

            ownershipTransferred = true;
            return (inner, bytes);
        }
        finally
        {
            if (!ownershipTransferred)
            {
                await temporary.DisposeAsync();
            }
        }
    }

    private static async Task<string> ReadTextAsync(ModSource source, string file)
    {
        var actual = source.Files.First(f => f.Equals(file, StringComparison.OrdinalIgnoreCase));
        using var reader = new StreamReader(source.Open(actual));
        return await reader.ReadToEndAsync();
    }

    /// <summary>Checks the mod's size and finds its name, and its UID when it is an add-in.</summary>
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

    private Task<MalwareScan> ScanAsync(List<LibraryModFile> files, string staging, CancellationToken cancellationToken) =>
        _scanner is null
            ? Task.FromResult(new MalwareScan(MalwareScanStatus.NotScanned, "No antivirus scan was set up."))
            : _scanner.ScanAsync(
                files.Select(f => new ScanTarget(f.RelativePath, _fileSystem.Path.Combine(staging, f.RelativePath.Replace('/', _fileSystem.Path.DirectorySeparatorChar)), f.Kind == ModFileKind.Program)).ToList(),
                cancellationToken);

    private string MetadataPath(string id) => _fileSystem.Path.Combine(_root, id + MetadataSuffix);

    private static Result ValidateSource(ModSource source)
    {
        if (source.Files.Count > FolderModLibrary.MaxFiles)
        {
            return Result.Failure(new Error(DiagnosticCodes.ModImportInvalid, $"{source.Name} contains too many files."));
        }

        long totalBytes;
        try
        {
            totalBytes = source.TotalBytes;
        }
        catch (OverflowException)
        {
            return Result.Failure(new Error(DiagnosticCodes.ModImportInvalid, $"{source.Name} reports an invalid expanded size."));
        }

        if (totalBytes < 0 || totalBytes > FolderModLibrary.MaxBytes)
        {
            return Result.Failure(new Error(DiagnosticCodes.ModImportInvalid, $"{source.Name} exceeds the allowed expanded size."));
        }

        return Result.Success();
    }
}
