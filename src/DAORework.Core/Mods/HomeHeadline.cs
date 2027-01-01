namespace DAORework.Core.Mods;

/// <summary>
/// Home's one card: a headline, one sentence and one button (ADR-0050 §1); a null <see cref="Button"/> needs none. Only a
/// change that stopped has an <see cref="OtherButton"/>, as neither way out is right for everyone (ADR-0066 §2).
/// </summary>
public sealed record HomeHeadline(HomeHeadlineKind Kind, string Title, string Sentence, string? Button, HomeButton Action, string? OtherButton = null);
