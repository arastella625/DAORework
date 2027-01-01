using Avalonia.Data.Converters;

namespace DAORework.App.Views;

/// <summary>
/// The first run's marks (ADR-0072), each drawn at the one size it's shown: <i>Welcome</i>'s open door, the Hall with
/// as many lanterns lit as its checks found, and the guide's doors, shut until <i>Play</i>.
/// </summary>
public static class FirstRunMarks
{
    public const string Welcome = "mark-shield-welcome-open-door";

    public const int WelcomeSize = 128;

    public const int HallSize = 120;

    public const string Doors = "mark-shield-applying-doors-shut";

    public const int DoorsSize = 128;

    /// <summary>Gets the Hall, by how many lanterns are lit.</summary>
    public static IReadOnlyList<string> Hall { get; } = ["mark-hall-unlit", "mark-hall-one-lit", "mark-hall-two-lit", "mark-hall-three-lit"];

    /// <summary>Gets every mark here with its size, shaded and bare alike.</summary>
    public static IEnumerable<(string Mark, int Size)> All =>
        Hall.Select(mark => (mark, HallSize)).Append((Welcome, WelcomeSize)).Append((Doors, DoorsSize));

    public static FuncValueConverter<int, string> HallMark { get; } = new(lit => Hall[Math.Clamp(lit, 0, Hall.Count - 1)]);
}
