namespace DAORework.Core.Preferences;

/// <summary>What is behind the header (ADR-0065 §1). Written by name in <c>preferences.json</c>.</summary>
public enum HeaderChoice
{
    /// <summary>The look's own backdrop (ADR-0058).</summary>
    Look,

    /// <summary>The player's own picture.</summary>
    Own,

    Nothing,
}
