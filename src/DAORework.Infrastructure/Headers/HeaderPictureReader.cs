using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Headers;

namespace DAORework.Infrastructure.Headers;

/// <summary>
/// Reads a player's own header (ADR-0065 §2): an Aseprite file, a GIF or a PNG, told apart by their bytes and never by
/// name. The file can come from anywhere, so one that is damaged, over a limit or lying about itself is a failure.
/// </summary>
public static class HeaderPictureReader
{
    public static Result<HeaderPicture> Read(ReadOnlyMemory<byte> file)
    {
        try
        {
            if (file.Length > HeaderPicture.MaxBytes)
            {
                throw HeaderPictureChecks.TooLarge(
                    $"That file is over {HeaderPicture.MaxBytes / (1024 * 1024)} MB.",
                    "Use a smaller picture or fewer frames, then choose it again.");
            }

            return Result.Success(AsepriteFile.IsOne(file.Span) ? new AsepriteFile().Read(file) : SkiaHeaderPicture.Read(file));
        }
        catch (HeaderPictureRefusedException refused)
        {
            return Result.Failure<HeaderPicture>(refused.Error);
        }
        catch (InvalidDataException)
        {
            return Result.Failure<HeaderPicture>(new Error(
                DiagnosticCodes.HeaderPictureUnreadable,
                "That file couldn't be read as a picture for the header.",
                "Choose an Aseprite file, a GIF or a PNG. If it's one of those, save it again first."));
        }
    }
}
