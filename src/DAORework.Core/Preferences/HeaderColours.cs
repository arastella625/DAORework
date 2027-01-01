namespace DAORework.Core.Preferences;

/// <summary>Whose colours a player's own header is drawn in (ADR-0065 §4). Written by name in <c>preferences.json</c>.</summary>
public enum HeaderColours
{
    /// <summary>As it was painted.</summary>
    Picture,

    /// <summary>Its greys, in the look's heading colour.</summary>
    Look,
}
