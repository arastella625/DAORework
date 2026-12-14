using System.IO.Abstractions.TestingHelpers;
using System.IO.Compression;
using SkiaSharp;

namespace DAORework.App.Tests.Fakes;

/// <summary>Made-up downloads with real pictures in them, saved where the made-up disk can find them.</summary>
internal static class MadeUpDownloads
{
    /// <summary>A real PNG of one colour with a pale circle, so a thumbnail of it shows something.</summary>
    public static byte[] Picture(int width, int height, SKColor color)
    {
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(color);
            using var paint = new SKPaint { Color = SKColors.Wheat };
            canvas.DrawCircle(width / 2f, height / 2f, height / 3f, paint);
        }

        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    /// <summary>A small chargenmorphcfg.xml: one base hair every copy shares, and the mod's own.</summary>
    public static string Morph(string hair) => $"""
        <morph_config>
          <hairs>
            <human_male>
              <resource name="hm_har_base" cut="0" />
              <resource name="{hair}" cut="0" />
            </human_male>
          </hairs>
        </morph_config>
        """;

    /// <summary>Saves a zip of the files at <paramref name="path"/>.</summary>
    public static void Save(MockFileSystem fileSystem, string path, params (string Name, byte[] Content)[] files)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in files)
            {
                using var entry = zip.CreateEntry(name).Open();
                entry.Write(content);
            }
        }

        fileSystem.AddFile(path, new MockFileData(buffer.ToArray()));
    }
}
