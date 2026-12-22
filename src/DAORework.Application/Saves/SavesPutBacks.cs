using DAORework.Core.Saves;

namespace DAORework.Application.Saves;

/// <summary>A profile's put-backs for History, newest first, and whether the last one stopped part way.</summary>
public sealed record SavesPutBacks(IReadOnlyList<SavesPutBackChange> Changes, bool IsUnfinished);
