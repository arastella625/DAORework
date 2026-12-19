using DAORework.Core.Diagnostics;

namespace DAORework.Application.Support;

/// <summary>Which profile to describe, and what its last check found, as the window shows it.</summary>
public sealed record DescribeForHelpRequest(string ProfileName, IReadOnlyList<DiagnosticIssue> LastCheck);
