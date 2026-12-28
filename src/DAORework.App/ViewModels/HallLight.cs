namespace DAORework.App.ViewModels;

/// <summary>One of the Hall's checks as Home lists it (ADR-0072 §2): its name, and whether its lantern is lit yet.</summary>
public sealed record HallLight(string Name, bool IsLit)
{
    /// <summary>Gets what a screen reader says: the name, and whether it's done.</summary>
    public string Said => IsLit ? $"{Name}, found" : Name;
}
