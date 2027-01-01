namespace DAORework.Application.Headers;

/// <summary>The header DAORework carries, to try or to paint over (ADR-0065 §7).</summary>
/// <param name="Picture">Its file's bytes.</param>
/// <param name="Name">Its file's name.</param>
public sealed record HeaderStarter(ReadOnlyMemory<byte> Picture, string Name);
