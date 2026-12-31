namespace DAORework.Core.Mods.Nexus;

/// <summary>
/// What Nexus said about one download, and when: it can quarantine a file later, so an answer is always shown with its
/// date (ADR-0074 §4). <see cref="FileName"/> and <see cref="ModId"/> are null when there was no match.
/// </summary>
public sealed record NexusAnswer(NexusAnswerKind Kind, DateTimeOffset CheckedAtUtc, string? FileName = null, int? ModId = null, bool IsWithdrawn = false);
