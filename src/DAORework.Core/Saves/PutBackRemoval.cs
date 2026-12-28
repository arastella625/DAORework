namespace DAORework.Core.Saves;

/// <summary>One file undoing a put-back takes away: the put-back added it, and it is still that copy.</summary>
public sealed record PutBackRemoval(string Path, string Sha256);
