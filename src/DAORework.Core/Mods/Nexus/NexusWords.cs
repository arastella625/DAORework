namespace DAORework.Core.Mods.Nexus;

/// <summary>
/// What an answer from Nexus says to the player (ADR-0074 §4, docs/VOICE.md). Never <i>safe</i>, and never
/// <i>verified</i>: a player would read either as a promise.
/// </summary>
public static class NexusWords
{
    public const string AddAgain = "Add its download again to check it with Nexus.";

    public static string Of(NexusAnswer answer)
    {
        ArgumentNullException.ThrowIfNull(answer);
        var same = $"This is the same file as {answer.FileName} on Nexus.";
        var words = answer.Kind switch
        {
            NexusAnswerKind.ScanPassed => $"{same} Nexus's virus scan found nothing.",
            NexusAnswerKind.NotScanned => $"{same} Nexus hasn't finished a virus scan of it.",
            NexusAnswerKind.TooLarge => $"{same} It's too large for Nexus's virus scan.",
            NexusAnswerKind.Quarantined => "Nexus has quarantined this file: its virus scan flagged it. That can be a false alarm, so check the mod's page before you use it.",
            _ => "Nexus doesn't have this exact file. It may come from another site, or have been changed.",
        };
        return answer.IsWithdrawn ? $"{words} It's no longer offered on Nexus." : words;
    }

    /// <summary>What it says while Nexus wants no more questions, rounded up so the player is never sent back too soon.</summary>
    public static string SlowDown(TimeSpan wait)
    {
        var minutes = Math.Max(1, (int)Math.Ceiling(wait.TotalMinutes));
        var hours = (int)Math.Ceiling(minutes / 60.0);
        var time = minutes == 1 ? "1 minute" : minutes <= 60 ? $"{minutes} minutes" : $"{hours} hours";
        return $"Nexus asked us to slow down. Try again in {time}.";
    }
}
