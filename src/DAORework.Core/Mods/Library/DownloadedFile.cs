namespace DAORework.Core.Mods.Library;

/// <summary>
/// The file the player downloaded, as it was before anything in it was unpacked (ADR-0074 §5, ADR-0063 §1): for a
/// <c>.dazip</c> inside a zip, the outer zip, since that is the file Nexus holds. The MD5 is lower-case hex. It only
/// asks Nexus which file this is; everything DAORework decides by itself uses the SHA-256.
/// </summary>
public sealed record DownloadedFile(string Name, string Md5, long SizeBytes);
