namespace DAORework.Core.Mods;

/// <summary>One of the Hall's three lanterns (ADR-0072 §2): what it stands for, and whether the check found it so.</summary>
public sealed record HallCheck(string Name, bool Passed);
