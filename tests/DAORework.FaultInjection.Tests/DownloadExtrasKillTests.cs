using System.IO.Compression;
using System.Text;
using System.Text.Json;
using DAORework.FaultInjection.Tests.Gate;
using Xunit;

namespace DAORework.FaultInjection.Tests;

/// <summary>
/// Adding a wrapped <c>.dazip</c> with its download's readme and picture (ADR-0049 §2), killed before each of its
/// writes: the Library never has a <c>mod.json</c> naming a picture that isn't there, and adding it again finishes it.
/// </summary>
public sealed class DownloadExtrasKillTests
{
    private static readonly DateTimeOffset _entryTime = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task AWrappedImport_KilledAtAnyWrite_LeavesNoHalfMod_AndAddingItAgainKeepsItsExtras()
    {
        using var folders = new GateFolders();
        var download = Path.Combine(folders.Downloads, "Gate Dog.zip");
        File.WriteAllBytes(download, Download());
        var library = Path.Combine(folders.AppData, "library");
        string[] import = ["mods", "import", download];
        var whole = await ChildCli.RunAsync(folders.AppData, ChildCli.NeverKill, import);
        Assert.Equal(0, whole.ExitCode);
        Assert.True(whole.Writes > 5, $"only {whole.Writes} writes counted: {whole.Output}");
        Assert.Equal(["download/shot.png"], Pictures(library));

        for (var killAt = 0; killAt < whole.Writes; killAt++)
        {
            Directory.Delete(library, recursive: true);
            var killed = await ChildCli.RunAsync(folders.AppData, killAt, import);
            Assert.True(killed.Killed, $"write {killAt}: {killed.Output}");
            Assert.True(Pictures(library) is [] or ["download/shot.png"], $"write {killAt} left a mod.json naming a missing picture");

            var again = await ChildCli.RunAsync(folders.AppData, ChildCli.NeverKill, import);
            Assert.True(again.ExitCode == 0, $"after write {killAt}: {again.Output}");
            Assert.Equal(["download/shot.png"], Pictures(library));
        }
    }

    // The pictures every mod.json lists that are on disk; a listed one that is missing fails the test straight away.
    private static List<string> Pictures(string library)
    {
        var found = new List<string>();
        foreach (var metadata in Directory.Exists(library) ? Directory.EnumerateFiles(library, "*.mod.json") : [])
        {
            var id = Path.GetFileName(metadata)[..^".mod.json".Length];
            using var json = JsonDocument.Parse(File.ReadAllText(metadata));
            var pictures = json.RootElement.EnumerateObject().First(p => p.Name.Equals("Pictures", StringComparison.OrdinalIgnoreCase)).Value;
            foreach (var picture in pictures.EnumerateArray().Select(p => p.GetString()!))
            {
                Assert.True(File.Exists(Path.Combine(library, id, picture.Replace('/', Path.DirectorySeparatorChar))), $"{picture} is listed but missing");
                found.Add(picture);
            }
        }

        return found;
    }

    private static byte[] Download() => Zip(
        ("dog.dazip", Zip(
            ("Manifest.xml", Encoding.UTF8.GetBytes("<Manifest Type=\"AddIn\"><AddInsList><AddInItem UID=\"gate_dog\" Name=\"Gate Dog\" /></AddInsList></Manifest>")),
            ("Contents/addins/gate_dog/dog.gda", new byte[20_000]))),
        ("readme.txt", "Lets the dog come along."u8.ToArray()),
        ("shot.png", new byte[5_000]));

    private static byte[] Zip(params (string Name, byte[] Content)[] entries)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in entries)
            {
                var entry = zip.CreateEntry(name);
                entry.LastWriteTime = _entryTime;
                using var stream = entry.Open();
                stream.Write(content);
            }
        }

        return buffer.ToArray();
    }
}
